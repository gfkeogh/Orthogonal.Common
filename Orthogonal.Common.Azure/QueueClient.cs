using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using q = Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
namespace Orthogonal.Common.Azure
{
	/// <summary>
	/// A helper class that acts as a client reader (popper or puller) of messages from an Azure Storage Queue.
	/// The class is designed for low to moderate message processing speed and does not use concurrency for
	/// high performance. Polling speed backs off in a linear manner when the queue is empty and resets when
	/// a message is received.
	/// </summary>
	public sealed class QueueClient : IDisposable
	{
		static readonly TraceSource tracer = new TraceSource(nameof(QueueClient));
		readonly q.QueueClient qc;
		readonly Timer timer;
		readonly int getmax;
		readonly int timeout;
		readonly int min;
		readonly int max;
		readonly Action<QMessage[]> callback;
		int current;

		/// <summary>
		/// Constructs a client for a Queue in an Azure Storage account.
		/// </summary>
		/// <param name="connectString">The Azure Storage connection string.</param>
		/// <param name="queueName">The name of the queue to poll.</param>
		/// <param name="getMaximum">The maximum number of messages to receive in each poll (1 to 32).</param>
		/// <param name="timeoutSeconds">The number of seconds after which an unprocessing message returns
		/// to the queue and becomes visible again (5 to 300).</param>
		/// <param name="minPollSeconds">The minimum polling seconds interval (1 to 3600).</param>
		/// <param name="maxPollSeconds">The maximum polling seconds interval (1 to 3600).</param>
		/// <param name="callback">A callback delegate that the caller provides to process an array of messages
		/// popped off the queue. The callback may be called quickly and sequentially on unpredictable threads.
		/// <i>Concurrent (overlapping) callbacks are not yet implemented.</i> Each callback is passed an array of
		/// <see cref="QMessage"/> objects encapsulating message data.
		/// </param>
		/// <remarks>
		/// <para>The client increases the polling interval from <paramref name="minPollSeconds"/> to
		/// the <paramref name="maxPollSeconds"/> each time the queue is found to be empty. When a message
		/// is received, the interval is reset to the minimum value. The resulting effect is that the polling
		/// interval increases linearly whenever the polled queue is empty, but resets to the minimum interval
		/// when a message is received.</para>
		/// <para>This class currently only supports returning queue message data as a string, not as a byte array.</para>
		/// <para>A TraceListener named <c>QueueClient</c> emits internal processing logging.</para>
		/// </remarks>
		/// <exception cref="ArgumentNullException">Thrown if any of the <paramref name="connectString"/>, <paramref name="queueName"/>,
		/// or <paramref name="callback"/> arguments are null.</exception>
		/// <exception cref="ArgumentOutOfRangeException">Throw if the <paramref name="minPollSeconds"/> or <paramref name="maxPollSeconds"/>
		/// is not from 1 to 3600, or if the maximum is less than the minimum, or the <paramref name="getMaximum"/> is not from 1 to 32.</exception>
		public QueueClient(string connectString, string queueName, int getMaximum, int timeoutSeconds, int minPollSeconds, int maxPollSeconds, Action<QMessage[]> callback)
		{
			connectString = connectString ?? throw new ArgumentNullException(nameof(connectString));
			queueName = queueName ?? throw new ArgumentNullException(nameof(queueName));
			callback = callback ?? throw new ArgumentNullException(nameof(callback));
			if (getMaximum < 1 || getMaximum > 32) throw new ArgumentOutOfRangeException(nameof(getMaximum));
			if (timeoutSeconds < 5 || timeoutSeconds > 300) throw new ArgumentOutOfRangeException(nameof(timeoutSeconds));
			if (minPollSeconds < 1 || minPollSeconds > 3600) throw new ArgumentOutOfRangeException(nameof(minPollSeconds));
			if (maxPollSeconds < 1 || maxPollSeconds > 3600 || maxPollSeconds < minPollSeconds) throw new ArgumentOutOfRangeException(nameof(maxPollSeconds));
			getmax = getMaximum;
			timeout = timeoutSeconds;
			min = minPollSeconds;
			max = maxPollSeconds;
			this.callback = callback;
			//var account = CloudStorageAccount.Parse(connectString);
			//var client = account.CreateCloudQueueClient();
			qc = new q.QueueClient(connectString, queueName);
			timer = new Timer(new TimerCallback(TimerCallback), null, Timeout.Infinite, Timeout.Infinite);
			Trace($"Created [{queueName},{getmax},{timeout},{min},{max}]");
		}

		/// <summary>
		/// Disposing of the class also disposes the internally used Timer.
		/// </summary>
		public void Dispose()
		{
			timer.Dispose();
		}

		/// <summary>
		/// Starts queue polling at the minimum interval.
		/// </summary>
		public void Start()
		{
			current = min;
			timer.Change(1000 * current, Timeout.Infinite);
			Trace($"Started {current}");
		}

		/// <summary>
		/// Stops queue polling.
		/// </summary>
		public void Stop()
		{
			timer.Change(Timeout.Infinite, Timeout.Infinite);
			Trace("Stopped");
		}

		async void TimerCallback(object state)
		{
			var result = await qc.ReceiveMessagesAsync(getmax, TimeSpan.FromSeconds(timeout));
			QueueMessage[] rawMessages = result.Value;
			if (rawMessages.Length == 0)
			{
				// No messages causes the delay to increase up to a maximum.
				if (current < max)
				{
					int inc = Math.Max(1, current / 2);
					current = Math.Min(current + inc, max);
					Trace($"Empty up to {current}");
				}
				else
				{
					Trace($"Empty at {current}");
				}
				timer.Change(1000 * current, Timeout.Infinite);
			}
			else
			{
				Trace($"Dequeued {rawMessages.Length} max {getmax}");
				var messages = rawMessages.Select(m => new QMessage(m.MessageId, (int)m.DequeueCount, m.Body.ToString())).ToArray();
				callback(messages);
				// After the caller has examined the messages via the callback, a flag in
				// each message indicates if it was processed successfully or not. Those
				// with a Success=false flag are not deleted and they remain in the queue.
				foreach (var message in messages)
				{
					if (message.Success)
					{
						QueueMessage original = rawMessages.First(x => x.MessageId == message.RawId);
						await qc.DeleteMessageAsync(original.MessageId, original.PopReceipt);
						Trace($"Completed {message.Id}");
					}
					else
					{
						Trace($"Failed {message.Id}");
					}
				}
				if (current > min)
				{
					current = min;
					Trace($"Down to {current}");
				}
				timer.Change(1000 * min, Timeout.Infinite);
			}
		}

		[Conditional("QTRACE")]
		static void Trace(string message)
		{
			tracer.TraceInformation(message);
		}
	}

	/// <summary>
	/// A strongly-typed wrapper class for information in a message popped off an Azure Queue.
	/// </summary>
	public sealed class QMessage
	{
		/// <summary>
		/// Constructs a QMessage object with information from a raw Azure message.
		/// </summary>
		/// <param name="rawId">The string Id of the message (expected to be in Guid format).</param>
		/// <param name="deqCount">The number of the times the message has been dequeued.</param>
		/// <param name="text">The content of the message as a string.</param>
		public QMessage(string rawId, int deqCount, string text)
		{
			RawId = rawId;
			DeqCount = deqCount;
			Text = text;
		}
		/// <summary>
		/// Gets the message Id (a Guid in string format).
		/// </summary>
		public string RawId { get; }
		/// <summary>
		/// Gets the message Id as a Guid.
		/// </summary>
		public Guid Id { get { return Guid.Parse(RawId); } }
		/// <summary>
		/// Gets the message dequeue count.
		/// </summary>
		public int DeqCount { get; }
		/// <summary>
		/// Gets the message context as a string.
		/// </summary>
		public string Text { get; }
		/// <summary>
		/// Gets or sets a flag indicating if the message was processed successfully or not.
		/// Set this property to False if the messge could not be processed and it will be
		/// returned to the queue and become visible again after a timeout period has elapsed.
		/// </summary>
		public bool Success { get; set; } = true;
	}
}
