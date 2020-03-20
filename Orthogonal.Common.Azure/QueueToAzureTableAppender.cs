using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using log4net;
using log4net.Appender;
using log4net.Core;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;

namespace Orthogonal.Common.Azure
{
	#region CLASS_START
	/// <summary>
	/// <para>A custom <a href="https://logging.apache.org/log4net/">log4net</a> appender that targets Azure Storage Tables.
	/// The class is derived from the <c>BufferingAppenderSkeleton</c> so that bursts of logging items accumulate and
	/// are moved to Azure when one of the following occurs:</para>
	/// <list type="number">
	/// <item><description>The number of buffered items reaches the buffer limit defined in <see cref="BufferingAppenderSkeleton.BufferSize"/> (default is 512).</description></item>
	/// <item><description>A background timer ticks at an interval specified in <see cref="AutoFlushSeconds"/> (default is 15). The timer ensures that
	/// a partially filled buffer will be emptied within a certain time interval, which guards against loss of a partial buffer
	/// in case of an application crash.</description></item>
	/// </list>
	/// </summary>
	/// <remarks>
	/// <para>The RowKey for inserted table rows is derived from the UTC log event time as a string in this format:</para>
	/// <code>
	/// yyyyMMddHHmmssfff-nnn
	/// </code>
	/// <para>The RowKey string is therefore a sortable date and time with millisecond resolution, suitable for efficient
	/// range searches in Azure queries. The <c>nnn</c> appended value is a 3 digit number that cycles from 000 to 999 to
	/// ensure that the RowKey is unique for up to 1000 items that arrive in the same time interval.</para>
	/// <para>This new version of the class was created on 02-Sep-2018 to take advantage of using a <c>BufferingAppenderSkeleton</c>
	/// as the base class. By combining the built-in buffer with a flush timer, the amount of code was reduced to a fraction of
	/// the size of the original class that used manual buffering and flushing.</para>
	/// </remarks>
	public sealed class QueueToAzureTableAppender : BufferingAppenderSkeleton
	{
		/// <summary>
		/// The minimum valid value for the <see cref="AutoFlushSeconds"/> property.
		/// </summary>
		public const int MinFlushSeconds = 5;
		/// <summary>
		/// The maximum valid value for the <see cref="AutoFlushSeconds"/> property.
		/// </summary>
		public const int MaxFlushSeconds = 300;
		Timer flushTimer;
		int flushSequence;
		CloudTable table;
		int cycle;
		string[] safeIgnoreKeys;

		#region Configuration Properties

		/// <summary>
		/// <b>log4net parameter property</b> : Specifies the Azure connection string containing account credentials.
		/// Environment variables in the format %NAME% may be used in the string. There is no default value and
		/// the parameter value must be configured.
		/// </summary>
		public string AzureConnectString { get; set; }
		/// <summary>
		/// <b>log4net parameter property</b> : Specifies the name of the destination Azure table. There is no default value and
		/// the parameter value must be specified in the configuration, or the calling application must specify the value in a
		/// GlobalContext property named 'TableName'. The latter option is designed for the rare situation where the caller must
		/// compose the table name at runtime.
		/// </summary>
		public string TableName { get; set; }
		/// <summary>
		/// <b>log4net parameter property</b> : Specifies the PartitionKey of Azure table rows.
		/// Environment variables in the format %NAME% may be used in the string. The
		/// default value is %COMPUTERNAME%, which is the NetBIOS name of the local computer.
		/// </summary>
		public string PartitionKey { get; set; } = Environment.MachineName;
		/// <summary>
		/// <b>log4net parameter property</b> : Specifies the number of seconds between auto-flushes.
		/// Valid range is 5 to 300. Default value is 15.
		/// </summary>
		public int AutoFlushSeconds { get; set; } = 15;
		/// <summary>
		/// <b>log4net parameter property</b> : Specifies if the log4net event <c>UserName</c> property value is logged.
		/// The default is False.
		/// </summary>
		public bool LogUser { get; set; }
		/// <summary>
		/// <b>log4net parameter property</b> : Specifies if the thread context properties are logged.
		/// The default is False. When this value is True, it is possible to log arbitrary property
		/// values into table rows by setting the log4net thread context properties like this example:
		/// <code>
		/// ThreadContext.Properties["WorkingSet"] = Process.GetCurrentProcess().WorkingSet;
		/// </code>
		/// This would cause a table row Int32 property named WorkingSet to be created when the current
		/// thread issues logging calls. This illustrates how performance information could be automatically
		/// added to logging output.
		/// </summary>
		public bool LogThreadProperties { get; set; }
		/// <summary>
		/// <b>log4net parameter property</b> : Optionally specifies a list of context property key names that
		/// will be ignored when <see cref="LogThreadProperties"/> is True. The list is a comma, space or
		/// semicolon separated list of key names.
		/// </summary>
		public string IgnoreThreadPropertyKeys { get; set; }

		#endregion

		#region Logging Overrides

		/// <ignore/>
		public async override void ActivateOptions()
		{
			Trace($"ActivateOptions");
			if (string.IsNullOrEmpty(AzureConnectString))
			{
				throw new ArgumentException($"log4net parameter '{nameof(AzureConnectString)}' is not configured");
			}
			if (AutoFlushSeconds < MinFlushSeconds || AutoFlushSeconds > MaxFlushSeconds)
			{
				throw new ArgumentOutOfRangeException($"log4net parameter '{nameof(AutoFlushSeconds)}' value {AutoFlushSeconds} is not in the range {MinFlushSeconds} to {MaxFlushSeconds}");
			}
			string overrideTable = (string)GlobalContext.Properties[nameof(TableName)];
			if (!string.IsNullOrEmpty(overrideTable))
			{
				TableName = overrideTable;
			}
			if (string.IsNullOrEmpty(TableName))
			{
				throw new ArgumentException($"log4net parameter '{nameof(TableName)}' is not configured or specified in a GlobalContext override");
			}
			if (string.IsNullOrEmpty(PartitionKey))
			{
				throw new ArgumentException($"log4net parameter '{nameof(PartitionKey)}' must be configured");
			}
			base.ActivateOptions();
			safeIgnoreKeys = IgnoreThreadPropertyKeys?.Split(";, ".ToCharArray(), StringSplitOptions.RemoveEmptyEntries) ?? new string[0];
			string conn = Environment.ExpandEnvironmentVariables(AzureConnectString);
			var account = CloudStorageAccount.Parse(conn);
			var client = account.CreateCloudTableClient();
			table = client.GetTableReference(TableName);
			await table.CreateIfNotExistsAsync();
			var span = TimeSpan.FromSeconds(AutoFlushSeconds);
			flushTimer = new Timer(FlushTimerProc, null, span, span);
		}

		/// <summary>
		/// The current buffer items are send to an Azure table as a batch operation
		/// on a worker thread.
		/// </summary>
		protected override void SendBuffer(LoggingEvent[] events)
		{
			ThreadPool.QueueUserWorkItem((o) =>
			{
				FlushToAzure((LoggingEvent[])o);
			}, events);
		}

		/// <summary>
		/// Closing the appender internally causes any buffered items to be flushed.
		/// </summary>
		protected override void OnClose()
		{
			flushTimer.Dispose();
			Trace($"OnClose");
			base.OnClose();
		}

		#endregion

		void FlushTimerProc(object state)
		{
			Trace($"flush {++flushSequence}");
			Flush();
		}

		async void FlushToAzure(LoggingEvent[] events)
		{
			Trace($"FlushToAzure --> {events.Length}");
			var batch = new TableBatchOperation();
			foreach (var e in events)
			{
				cycle = ++cycle % 1000;
				string rowkey = string.Format("{0:yyyyMMddHHmmssfff}-{1:D3}", e.TimeStampUtc, cycle);
				var dte = new DynamicTableEntity(PartitionKey, rowkey);
				dte.Properties.Add("Level", EntityProperty.GeneratePropertyForInt(e.Level.Value / 10000));
				dte.Properties.Add("Message", EntityProperty.GeneratePropertyForString(e.RenderedMessage));
				dte.Properties.Add("ThreadId", EntityProperty.GeneratePropertyForInt(Thread.CurrentThread.ManagedThreadId));
				if (e.UserName != null && LogUser)
				{
					dte.Properties.Add("User", EntityProperty.GeneratePropertyForString(e.UserName));
				}
				if (e.ExceptionObject != null)
				{
					var basex = e.ExceptionObject.GetBaseException();
					dte.Properties.Add("ErrorType", EntityProperty.GeneratePropertyForString(basex.GetType().Name));
					dte.Properties.Add("ErrorMessage", EntityProperty.GeneratePropertyForString(basex.Message));
					dte.Properties.Add("ErrorStack", EntityProperty.GeneratePropertyForString(e.ExceptionObject.StackTrace));
				}
				string[] propkeys = e.Properties?.GetKeys();
				if (LogThreadProperties && propkeys != null)
				{
					// Some property key names are in the format log4net:xxxxx and we want to
					// skip these special properties. We don't know exactly how many special
					// key name formats there are, so for now just skip everything with a ':'
					// in the name. We also skip property key names that match entries in an
					// optional list of ignore names.
					var props = propkeys.Select(k => new { Key = k, Value = e.Properties[k] })
						.Where(x => !x.Key.Contains(":") && !safeIgnoreKeys.Contains(x.Key) && x.Value != null)
						.ToArray();
					foreach (var prop in props)
					{
						dte.Properties.Add(prop.Key, EntityProperty.CreateEntityPropertyFromObject(prop.Value));
					}
				}
				batch.Add(TableOperation.Insert(dte));
			}
			try
			{
				if (batch.Count > 0)
				{
					var trlist = await table.ExecuteBatchAsync(batch);
					string s = string.Join("+", trlist.Select(x => x.HttpStatusCode));
					Trace($"azure result count {trlist.Count} {s}");
				}
			}
			catch (Exception ex)
			{
				// Don't know what to do with a logging row insert failure.
				// How do you log an error in error logging? For now just
				// chuck into the trace in the hope that someone will see it.
				// Failure to catch an error here did actually cause an Azure
				// deployed app to create a application failure log entry.
				Trace(ex.ToString());
			}
		}

		[Conditional("INNER_TRACE")]
		void Trace(string message)
		{
			System.Diagnostics.Trace.WriteLine($"@ {Thread.CurrentThread.ManagedThreadId} {message}");
		}
	}
	#endregion CLASS_END
}
