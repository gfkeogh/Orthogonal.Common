using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;

// Created by Greg Keogh <gfkeogh@gmail.com> http://www.orthogonal.com.au/computers
// This file is not subject to any copyright restrictions. The author has published
// the project in the public domain in case it may have educational value or assist
// the productivity of other software developers. Please send bug reports, suggestions
// or enhancements to the author.

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// An unbuffered stream that wraps the <a href="https://qrng.anu.edu.au/API/api-demo.php">ANU Quantum Random Number Server API</a>.
	/// Calling applications can decorate this simple Stream with a <see cref="BufferedStream"/> to
	/// improve efficiency by retrieving larger chunks of random data with less possibly wasted bytes.
	/// A related utility class called <see cref="QuantumRandom"/> which mimics the standard <c>Random</c> class
	/// and a buffered QuantumStream as its source of random bytes.
	/// </summary>
	/// <remarks>This class is part of a library targeting Framework 4.0 so the Task-based asynchronous Stream methods
	/// are not available. This class fully implements the APM pattern in the <see cref="BeginRead(byte[], int, int, AsyncCallback, object)"/>
	/// and <see cref="EndRead(IAsyncResult)"/> methods.</remarks>
	public class QuantumStream : Stream
	{
		readonly DataContractJsonSerializer jsonser;

		public QuantumStream()
		{
			jsonser = new DataContractJsonSerializer(typeof(QuantumResponse));
		}

		#region Unused Stream Implementation

		/// <summary>
		/// Always returns true.
		/// </summary>
		public override bool CanRead
		{
			get { return true; }
		}

		/// <summary>
		/// Always returns false.
		/// </summary>
		public override bool CanSeek
		{
			get { return false; }
		}

		/// <summary>
		/// Always return false;
		/// </summary>
		public override bool CanWrite
		{
			get { return false; }
		}

		/// <summary>
		/// Throws InvalidOperationException.
		/// </summary>
		public override void Flush()
		{
			throw new InvalidOperationException();
		}

		/// <summary>
		/// Throws InvalidOperationException.
		/// </summary>
		public override long Length
		{
			get { throw new InvalidOperationException(); }
		}

		/// <summary>
		/// Throws InvalidOperationException.
		/// </summary>
		public override long Position
		{
			get { throw new InvalidOperationException(); }
			set { throw new InvalidOperationException(); }
		}

		/// <summary>
		/// Throws InvalidOperationException.
		/// </summary>
		public override long Seek(long offset, SeekOrigin origin)
		{
			throw new InvalidOperationException();
		}

		/// <summary>
		/// Throws InvalidOperationException.
		/// </summary>
		public override void SetLength(long value)
		{
			throw new InvalidOperationException();
		}

		/// <summary>
		/// Throws InvalidOperationException.
		/// </summary>
		public override void Write(byte[] buffer, int offset, int count)
		{
			throw new InvalidOperationException();
		}

		#endregion

		/// <summary>
		/// Synchronously reads bytes from the web service and places them in an existing buffer.
		/// </summary>
		/// <remarks>The server returns hex pairs in blocks of 1 to 1024, in block arrays of 1 to 1024.
		/// A calculation is made on the desired count to determine the best block length and array count
		/// that results in an optimal service call that returns the smallest number of bytes GE the
		/// desired count, thereby minimising trailing wastage.</remarks>
		/// <param name="buffer">The buffer to receive the bytes.</param>
		/// <param name="offset">The offset into the buffer to start writing bytes.</param>
		/// <param name="count">The count of bytes to receive.</param>
		/// <returns>The number of bytes received (always equal to <paramref name="count"/>).</returns>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="buffer"/> is null.</exception>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="count"/> is not in the range
		/// 1 to the current supported maximum of 262144 (256KB).</exception>
		public override int Read(byte[] buffer, int offset, int count)
		{
			if (buffer == null)
			{
				throw new ArgumentNullException("buffer");
			}
			string fullUri = GenerateBestUri(count);
			System.Diagnostics.Trace.WriteLine("#### " + fullUri);
			var client = new WebClient();
			using (var stream = client.OpenRead(fullUri))
			{
				var response = (QuantumResponse)jsonser.ReadObject(stream);
				if (!response.success)
				{
					throw new Exception($"Quantum random number web service failed to return {count} bytes");
				}
				string fullhex = string.Join("", response.data);
				byte[] tempbuff = Enumerable.Range(0, count).Select(n => byte.Parse(fullhex.Substring(2 * n, 2), NumberStyles.HexNumber)).ToArray();
				Buffer.BlockCopy(tempbuff, 0, buffer, offset, count);
			}
			return count;
		}

		/// <summary>
		/// Begins an asynchronous operation to read bytes from the Quantum web service and place them in an existing buffer.
		/// </summary>
		/// <param name="buffer">The buffer to receive the bytes.</param>
		/// <param name="offset">The offset into the buffer to start writing bytes.</param>
		/// <param name="count">The count of bytes to receive.</param>
		/// <param name="callback">An optional asynchronous callback, to be called when the read operation is complete.</param>
		/// <param name="state">User data to be passed to the <see cref="EndRead(IAsyncResult)"/> method.</param>
		/// <returns>An <see cref="IAsyncResult"/> that represents the asynchronous read, which could still be pending.</returns>
		public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
		{
			var client = new WebClient();
			var result = new ReadResult(state, client);
			client.OpenReadCompleted += (s, e) =>
			{
				try
				{
					var response = (QuantumResponse)jsonser.ReadObject(e.Result);
					if (!response.success)
					{
						result.SetError(new Exception($"Quantum random number web service failed to return {count} bytes"));
					}
					else
					{
						string fullhex = string.Join("", response.data);
						byte[] tempbuff = Enumerable.Range(0, count).Select(n => byte.Parse(fullhex.Substring(2 * n, 2), NumberStyles.HexNumber)).ToArray();
						Buffer.BlockCopy(tempbuff, 0, buffer, offset, tempbuff.Length);
						result.SetCount(tempbuff.Length);
					}
				}
				catch (Exception ex)
				{
					result.SetError(ex);
				}
				callback?.Invoke(result);
			};
			string bestUri = GenerateBestUri(count);
			client.OpenReadAsync(new Uri(bestUri));
			return result;
		}

		/// <summary>
		/// Waits for the pending asynchronous read to complete.
		/// </summary>
		/// <param name="asyncResult">The reference to the pending asynchronous request to finish.</param>
		/// <returns>The number of bytes read from the stream. This value will always be equal to the count
		/// of bytes that were requested.</returns>
		public override int EndRead(IAsyncResult asyncResult)
		{
			// TODO: How to check that the same asyncResult object is being used for Start and End operations?
			var result = (ReadResult)asyncResult;
			if (!result.IsCompleted)
			{
				result.AsyncWaitHandle.WaitOne();
			}
			result.Dispose();
			if (result.Error != null)
			{
				throw result.Error;
			}
			return result.ReadCount;
		}

		/// <summary>
		/// Gets or sets the string format pattern that constructs the full URL of the
		/// random number service. The <c>{0}</c> and <c>{1}</c> format items will be replaced
		/// with the internally calculated block size and array length respectively.
		/// Modify this property with care. See the ANU web pages for API documentation
		/// that describes the URL and parameters.
		/// </summary>
		public string UriPattern { get; set; } = "https://qrng.anu.edu.au/API/jsonI.php?type=hex16&size={0}&length={1}";

		string GenerateBestUri(int count)
		{
			const int MaxArrayCount = 1024;     // This is specified by the ANU
			const int MinBlockLength = 16;      // Our choice to avoid too many small blocks
			const int MaxBlockLength = 256;     // Our choice which limits the max data returnable
			int minBlockLen = Math.Min(count, MinBlockLength);
			var query = from blockLen in Enumerable.Range(minBlockLen, MaxBlockLength - minBlockLen + 1)
						let quot = count / blockLen
						let rem = count % blockLen
						let arrayCount = rem > 0 ? quot + 1 : quot
						let waste = (blockLen * arrayCount) - count
						where arrayCount <= MaxArrayCount
						select new { blockLen, arrayCount, waste };
			var candidates = query.OrderBy(q => q.waste).ThenByDescending(q => q.blockLen);
			var best = candidates.FirstOrDefault();
			if (best == null)
			{
				throw new ArgumentOutOfRangeException(nameof(count));
			}
			return string.Format(CultureInfo.InvariantCulture, UriPattern, best.blockLen, best.arrayCount);
		}

		#region Private Helper Classes

#pragma warning disable IDE1006

		/// <summary>
		/// An internal class to receive a deserialized Quantum Json response.
		/// Duplicated in CryptoUtils.
		/// </summary>
		[DataContract]
		sealed class QuantumResponse
		{
			[DataMember]
			public string type { get; set; }
			[DataMember]
			public int length { get; set; }
			[DataMember]
			public int size { get; set; }
			[DataMember]
			public string[] data { get; set; }
			[DataMember]
			public bool success { get; set; }
		}

#pragma warning restore IDE1006

		/// <summary>
		/// An internal helper class to communicate data between the asynchronous BeginRead and EndRead methods.
		/// </summary>
		sealed class ReadResult : IAsyncResult, IDisposable
		{
			readonly object _state;
			WaitHandle _handle;
			bool _completed;
			public ReadResult(object state, WebClient client)
			{
				_state = state;
				Client = client;
				_handle = new EventWaitHandle(false, EventResetMode.ManualReset);
			}
			public object AsyncState
			{
				get { return _state; }
			}
			public WaitHandle AsyncWaitHandle
			{
				get { return _handle; }
			}
			public bool CompletedSynchronously
			{
				get { return false; }
			}
			public bool IsCompleted
			{
				get { return _completed; }
			}
			public WebClient Client { get; private set; }
			public Exception Error { get; private set; }
			public int ReadCount { get; private set; }
			public void SetError(Exception error)
			{
				_completed = true;
				Error = error;
				((EventWaitHandle)_handle).Set();
			}
			public void SetCount(int count)
			{
				_completed = true;
				ReadCount = count;
				((EventWaitHandle)_handle).Set();
			}

			public void Dispose()
			{
				if (_handle != null)
				{
					_handle.Dispose();
					_handle = null;
				}
				if (Client != null)
				{
					Client.Dispose();
					Client = null;
				}
			}
		}

		#endregion
	}
}
