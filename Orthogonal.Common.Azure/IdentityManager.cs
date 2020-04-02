using System;
using System.Collections.Generic;
using Microsoft.WindowsAzure.Storage.Table;

namespace Orthogonal.Common.Azure
{
	#region CLASS_START
	/// <summary>
	/// <para>
	/// A utility class that delivers independent persistent sequences of increasing Int64 values.
	/// The class was created as an experimental way of implementing an auto-increment RowKey in
	/// Azure Tables. For a technical discussion of how this class works and why it was created, see the
	/// <a href="https://dev.azure.com/orthogonal/Orthogonal.Common/_wiki/wikis/Orthogonal.Common.wiki/59/Azure-Table-Auto-Increment" target="_blank">Azure Table Auto-Increment</a>
	/// Azure DevOps Wiki page.</para>
	/// <para>
	/// NOTE: This class was mostly created as an academic exercise for a home-grown project which is now deprecated.
	/// Although the class works as intended, using SQL style <i>Identity</i> numbers as keys in an Azure
	/// Table is of questionable practical use and it may be preferable to generate some form of artifical keys.
	/// For more information see <a href="https://gfkeogh.blogspot.com/2019/09/memorable-computer-generated-keys.html">Memorable Computer Generated Keys</a>.
	/// </para>
	/// </summary>
	public sealed class IdentityManager
	{
		const string ColumnName = "NextId";
		const string TableName = "IdentityManager";
		const string PartitionKey = "AccountGlobal";
		readonly CloudTable table;
		readonly Dictionary<string, Queue<long>> queues;
		readonly Dictionary<string, DateTime> lastTimes;

		/// <summary>
		/// Constructs an identity key manager that uses an existing table client.
		/// </summary>
		/// <param name="tableClient">A reference to an existing <see cref="CloudTableClient"/>
		/// that will be used to manage the table that persists the next available value in the
		/// sequences.</param>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="tableClient"/>
		/// argument is null.</exception>
		[CLSCompliant(false)]
		public IdentityManager(CloudTableClient tableClient)
		{
			if (tableClient == null) throw new ArgumentNullException("tableClient");
			queues = new Dictionary<string, Queue<long>>();
			lastTimes = new Dictionary<string, DateTime>();
			table = tableClient.GetTableReference(TableName);
			table.CreateIfNotExists();
		}

		long _seed = 1000000L;
		/// <summary>
		/// Gets or sets the seed value for starting a new sequence. The valid seed range is
		/// from 1 to 10^12. The default seed value is 10^6, which is chosen so that when the
		/// sequence of numbers are converted to RowKey string values they will become sortable
		/// six-character strings "1000000", "1000001", "1000002", etc. Nine million sequence values
		/// can be generated before the RowKey becomes seven characters long and causes sorting
		/// anomalies. Note that starting from 1 produces sorting anomalies quickly, as numbers
		/// will sort like this as strings: "1", "10", "100", "11", "12", etc. By seeding at one
		/// million, good sorting behaviour is maintained for an acceptably long range.
		/// </summary>
		public long Seed
		{
			get { return _seed; }
			set
			{
				if (value < 1 || value < 1000000000000L)
				{
					throw new ArgumentOutOfRangeException("value", "Valid Seed range is 1 to 10^12");
				}
				_seed = value;
			}
		}

		/// <summary>
		/// Gets the next integer in a sequence for a table name.
		/// </summary>
		/// <param name="tableName">The table name associated with the sequence. This value is
		/// effectively the <i>key</i> to a sequence.</param>
		/// <returns>An In64 value that will be greater than the previously returned
		/// value in a sequence for the same <paramref name="tableName"/>. The sequence
		/// may be discontinuous (have gaps), but will always be increasing.</returns>
		public long Next(string tableName)
		{
			if (tableName == null)
			{
				throw new ArgumentNullException("tableName");
			}
			long aheadCount = 1;
			if (lastTimes.TryGetValue(tableName, out DateTime lastSeqTime))
			{
				//-----------------------------------------------------------------
				// A simple speed test to increase the reserved queue of Ids if
				// the rate goes past 1 per 5 seconds. This could be make smarter,
				// perhaps by checking if the rate is high within a certain
				// recent history limit.
				//-----------------------------------------------------------------
				double secs = DateTime.UtcNow.Subtract(lastSeqTime).TotalSeconds;
				aheadCount = (long)(5.0 / Math.Max(0.05, secs));   // limit 1-100
				if (aheadCount == 0) ++aheadCount;
				//Console.WriteLine($"DEBUG >> {tableName} {secs} {aheadCount}");
				//-----------------------------------------------------------------
				lastTimes[tableName] = DateTime.UtcNow;
			}
			else
			{
				lastTimes.Add(tableName, DateTime.UtcNow);
			}
			if (!queues.TryGetValue(tableName, out Queue<long> queue))
			{
				queue = new Queue<long>();
				queues.Add(tableName, queue);
			}
			if (queue.Count == 0)
			{
				// The cache for this sequence is empty so it needs to be
				// filled with the look ahead count of following numbers in
				// the sequence. For slow usage the count will be 1, but
				// for more rapid usage the count will increase.
				long start = SafeGetNext(tableName);
				for (long i = 0; i < aheadCount; i++)
				{
					queue.Enqueue(start + i);
				}
				InnerPutNext(tableName, start + aheadCount);
			}
			return queue.Dequeue();
		}

		#region Private Helpers

		/// <summary>
		/// Gets the next number in a table sequence, silently creating the
		/// sequence if it doesn't exist.
		/// </summary>
		long SafeGetNext(string tableName)
		{
			long? nextId = InnerGetNext(tableName);
			if (nextId == null)
			{
				InnerPutNext(tableName, _seed + 1);
				return _seed;
			}
			return nextId.Value;
		}

		/// <summary>
		/// Gets the next number in a table sequence, returning null if the sequence doesn't exist.
		/// </summary>
		long? InnerGetNext(string tableName)
		{
			var oper = TableOperation.Retrieve(PartitionKey, tableName);
			var tr = table.Execute(oper);
			if (tr.Result == null)
			{
				return null;
			}
			return ((DynamicTableEntity)tr.Result).Properties[ColumnName].Int64Value.Value;
		}

		/// <summary>
		/// Puts (persists) the next number in a table sequence, silently inserting or
		/// replacing any existing sequence and ignoring any possible concurrency error.
		/// </summary>
		void InnerPutNext(string tableName, long nextId)
		{
			var dte = new DynamicTableEntity(PartitionKey, tableName);
			dte.Properties.Add(ColumnName, EntityProperty.GeneratePropertyForLong(nextId));
			var oper = TableOperation.InsertOrReplace(dte);
			table.Execute(oper);
		}

		#endregion
	}
	#endregion CLASS_END
}
