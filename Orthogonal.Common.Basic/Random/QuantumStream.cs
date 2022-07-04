using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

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
	/// A related utility class called <see cref="QuantumRandom"/> mimics the standard <c>Random</c> class
	/// and uses a buffered QuantumStream as its source of random bytes.
	/// </summary>
	public class QuantumStream : Stream
	{
		#region Not implemented abstract methods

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

		#region Public API

		/// <summary>
		/// Gets or sets the string format pattern that constructs the full URL of the
		/// random number service. The <c>{0}</c> and <c>{1}</c> format items will be replaced
		/// with the internally calculated block size and array length respectively.
		/// Modify this property with care. See the ANU web pages for API documentation
		/// that describes the URL and parameters.
		/// </summary>
		public string UriPattern { get; set; } = "https://qrng.anu.edu.au/API/jsonI.php?type=hex16&size={0}&length={1}";

		/// <summary>
		/// Synchronously reads bytes from the web service and places them in an existing buffer.
		/// </summary>
		/// <param name="buffer">The buffer to receive the bytes.</param>
		/// <param name="offset">The offset into the buffer to start writing bytes.</param>
		/// <param name="count">The count of bytes to receive.</param>
		/// <returns>The number of bytes received (always equal to <paramref name="count"/>).</returns>
		/// <exception cref="Exception">Thrown if the web service response indicated failure.</exception>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="count"/> is not in the range
		/// 1 to the current supported maximum of 262144 (256KB).</exception>
		public override int Read(byte[] buffer, int offset, int count)
		{
			string fullUri = GenerateBestUri(count);
			DateTime now = DateTime.Now;
			string json = Client.GetStringAsync(fullUri).Result;
			System.Diagnostics.Trace.WriteLine($"#### --> Read(#{buffer.Length},{offset},{count}) [{DateTime.Now.Subtract(now).TotalSeconds:F3}]");
			return InnerJsonToBytes(json, buffer, offset, count);
		}

		/// <summary>
		/// Asynchronously reads bytes from the web service and places them in an existing buffer.
		/// </summary>
		/// <param name="buffer">The buffer to receive the bytes.</param>
		/// <param name="offset">The offset into the buffer to start writing bytes.</param>
		/// <param name="count">The count of bytes to receive.</param>
		/// <param name="cancellationToken">Currently not used.</param>
		/// <returns>An asyncronous Task whose Result property will contain the number of bytes read. The value will always
		/// be the same as the <paramref name="count"/> parameter value.</returns>
		/// <exception cref="Exception">Thrown if the web service response indicated failure.</exception>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="count"/> is not in the range
		/// 1 to the current supported maximum of 262144 (256KB).</exception>
		public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			string fullUri = GenerateBestUri(count);
			DateTime now = DateTime.Now;
			string json = await Client.GetStringAsync(fullUri);
			System.Diagnostics.Trace.WriteLine($"#### --> ReadAsync(#{buffer.Length},{offset},{count}) [{DateTime.Now.Subtract(now).TotalSeconds:F3}]");
			return InnerJsonToBytes(json, buffer, offset, count);
		}

		#endregion

		#region Helper Members

		/*
			https://qrng.anu.edu.au/API/jsonI.php?type=hex16&size=8&length=4
			returns
			{"type":"string","length":4,"size":8,"data":["b5d34fbecfb34c2b","92a465634204a587","e427dcc7ba0d6895","1658a9d1e6386931"],"success":true}
		*/

		static readonly Regex Reg1 = new Regex(@"success"":\s*(\w+)");
		static readonly Regex Reg2 = new Regex(@"\[(.+)\]");

		/// <summary>
		/// The single-line JSON is Regex parsed to get the data string(s) which are joined and converted to a buffer.
		/// </summary>
		static int InnerJsonToBytes(string json, byte[] buffer, int offset, int count)
		{
			var m = Reg1.Match(json);
			if (!m.Success) throw new Exception("Can't find success");
			bool? success = bool.TryParse(m.Groups[1].Value, out bool b) ? b : (bool?)null;
			if (success == null) throw new Exception($"Quantum web service response success not recognised '{m.Groups[1].Value}'");
			if (success == false) throw new Exception("Quantum web service response indicates failure");
			m = Reg2.Match(json);
			string[] datas = m.Groups[1].Value.Split(',');
			string hex = string.Join("", datas.Select(d => d.Substring(1, d.Length - 2)));
			HexToBytes(hex, buffer, offset, count);
			return count;
		}

		HttpClient _client;
		HttpClient Client => LazyInitializer.EnsureInitialized(ref _client, () => new HttpClient());

		protected override void Dispose(bool disposing)
		{
			_client?.Dispose();
			base.Dispose(disposing);
		}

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
			if (best == null)throw new ArgumentOutOfRangeException(nameof(count));
			return string.Format(CultureInfo.InvariantCulture, UriPattern, best.blockLen, best.arrayCount);
		}

		static byte[] HexTab = new byte[]
		{
			0,  1,  2,  3,  4,  5,  6,  7,  8,  9,  0,  0,  0,  0,  0,  0,  // 0x30-39 = 0-9
			0, 10, 11, 12, 13, 14, 15,  0,  0,  0,  0,  0,  0,  0,  0,  0,  // 0x41-46 = A-F
			0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,
			0, 10, 11, 12, 13, 14, 15,  0,  0,  0,  0,  0,  0,  0,  0,  0,  // 0x61-66 = a-f
		};

		/// <summary>
		/// 'Fast' unchecked conversion of hex char pairs to bytes.
		/// </summary>
		static void HexToBytes(string hex, byte[] buffer, int offset, int count)
		{
			for (int i = 0; i < count; i++)
			{
				int hx1 = i * 2;
				int hx2 = hx1 + 1;
				byte b1 = HexTab[hex[hx1] - 0x30];
				byte b2 = HexTab[hex[hx2] - 0x30];
				buffer[i + offset] = (byte)(b1 << 4);
				buffer[i + offset] |= b2;
			}
		}

		#endregion
	}
}
