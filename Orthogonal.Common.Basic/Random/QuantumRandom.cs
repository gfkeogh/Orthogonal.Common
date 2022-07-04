using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// Created by Greg Keogh <gfkeogh@gmail.com> http://www.orthogonal.com.au/computers
// This file is not subject to any copyright restrictions. The author has published
// the project in the public domain in case it may have educational value or assist
// the productivity of other software developers. Please send bug reports, suggestions
// or enhancements to the author.

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// <para>
	/// A class that mimics the standard <see cref="Random"/> class using <i>real</i> random data
	/// provided by a public web service.
	/// </para>
	/// <para>
	/// This class internally uses a <see cref="BufferedStream"/> which wraps a <see cref="QuantumStream"/>
	/// that returns the raw random data from the <a href="https://www.anu.edu.au/">Australian National Univerity</a>'s
	/// web service over the <a href="https://qrng.anu.edu.au/">Quantum Random Number</a> generator.
	/// </para>
	/// <para>
	/// Although the public API is similar to the standard Random class, all of the methods are
	/// asynchronous because the underlying data is provided though asynchronous calls to a
	/// web service. For the same reason, this class is Disposible so that the internal web service client
	/// can be disposed when callers are finished using it.
	/// </para>
	/// <para>
	/// This class provides some extra general purpose public methods for convenience.
	/// </para>
	/// <para>
	/// <i>Real</i> random numbers cannot be generated at the continuous high-speed available from
	/// the standard Random class. See the Remarks section for notes about possible performance issues
	/// due to calling a web service to retrieve random data.
	/// </para>
	/// </summary>
	/// <remarks>
	/// <para>
	/// <b>Performance Notes</b>
	/// </para>
	/// <para>
	/// This class maintains an internal buffer of random bytes returned by the ANU's QRNG web service.
	/// Depending on which methods are called and how often, the buffer will be replenished at unpredictable
	/// intervals by asynchronous calls to the web service. Each service call may produce an unpredictable
	/// delay that depends on the amount of data being retrieved and external factors such as network speed.
	/// </para>
	/// <para>
	/// Due to the asynchronous data feed, this class cannot produce random data at the speed of the standard
	/// Random class, which may generate a million numbers per second continuously. If you need a continuous
	/// high-speed stream of random numbers then you should use the Random class, or for cryptographically
	/// stong random numbers you should use the
	/// <a href="https://docs.microsoft.com/en-us/dotnet/api/system.security.cryptography.randomnumbergenerator.getbytes?view=net-6.0">RandomNumberGenerator</a>
	/// class.
	/// </para>
	/// <para>
	/// It may be considered a trade-off that <i>pseudo-random</i> numbers can be generated at very high speed,
	/// but <i>real</i> random numbers can only be retreived at a more modest speed. This is unlikely to be
	/// a practical problem in typical business usage scenarios.
	/// </para>
	/// <para>
	/// To workaround the possible performance penalty of making bursts of asynchronous calls to retreive single random
	/// numbers in the traditional manner, the methods <see cref="NextInts(int)"/> and <see cref="NextInt64s(int)"/>
	/// are provided to return arrays of random numbers, effectively returning them in <i>batches</i>.
	/// </para>
	/// <para>
	/// <b>Author's Notes</b>
	/// </para>
	/// <para>
	/// <i>Some time in the last year or so the QRNG web service seems to have become slower. I vaguely recall retrieving
	/// 100K of data in about one second during my early experiments with the service. While updating this class in June
	/// 2022 I noticed my unit tests were dreadfully slow, and some debugging revealed that it was taking about 16 seconds
	/// to retrieve only 8K of data. So there has clearly been some dramatic change in performance characteristics of the
	/// web service. Perhaps it has changed hosting, or changed geo location, or maybe it's being throttled, I'm not sure.</i>
	/// </para>
	/// </remarks>
	public class QuantumRandom : IDisposable
	{
		const int MinBufferSize = 128;
		const int MaxBufferSize = 256 * 1024;
		const int MaxIntArrayCount = 2000;
		const int MaxLongArrayCount = 1000;
		readonly QuantumStream qstream;
		readonly BufferedStream bstream;

		#region Lifetime

		/// <summary>
		/// Constructs a Quantum random number generator with an internal buffer size of 4KB.
		/// </summary>
		public QuantumRandom()
			: this(4096)
		{
		}

		/// <summary>
		/// Constructs a Quantum random number generator with a specified internal buffer size.
		/// </summary>
		/// <param name="bufferSize">The size of the internal data buffer. Valid range is 128
		/// to 262144 (256 KB).</param>
		public QuantumRandom(int bufferSize)
		{
			if ((bufferSize < MinBufferSize) || (bufferSize > MaxBufferSize))
			{
				throw new ArgumentOutOfRangeException("bufferSize", $"Valid range is {MinBufferSize} to {MaxBufferSize}");
			}
			qstream = new QuantumStream();
			bstream = new BufferedStream(qstream, bufferSize);
		}

		/// <summary>
		/// Disposes the random generator and the buffered stream that is internally used
		/// to receive the data from the web service.
		/// </summary>
		public void Dispose()
		{
			bstream.Dispose();
		}

		#endregion

		#region Random Method Mimics

		/// <summary>
		/// Returns a random non-negative signed 32-bit integer.
		/// </summary>
		/// <returns>A 32-bit signed integer greater than or equal to 0 and less than <see cref="Int32.MaxValue"/>.</returns>
		public async Task<int> Next()
		{
			while (true)
			{
				int n = BitConverter.ToInt32(await GetBytes(4), 0) & 0x7fffffff;
				if (n < int.MaxValue)
				{
					return n;
				}
			}
		}

		/// <summary>
		/// Returns an array of random non-negative signed 32-bit integers.
		/// </summary>
		/// <param name="count">The count of integers to return.</param>
		/// <returns>An array of 32-bit signed integers with values greater than or equal to zero and less thatn <see cref="Int32.MaxValue"/>.</returns>
		/// <remarks>This method is for convenience only and is not defined in the .NET Random class.</remarks>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="count"/> is not in the inclusive range 0 to 2000.</exception>
		public async Task<int[]> NextInts(int count)
		{
			if (count < 0 || count > MaxIntArrayCount) throw new ArgumentOutOfRangeException($"Valid range is 0 to {MaxIntArrayCount}", nameof(count));
			byte[] bytes = await GetBytes(count * sizeof(int));
			return Enumerable.Range(0, count).Select(n => (int)(BitConverter.ToUInt32(bytes, n * sizeof(int)) & 0x7fffffff)).ToArray();
		}

		/// <summary>
		/// Returns a random non-negative 32-bit signed number less than an upper limit.
		/// </summary>
		/// <param name="maxValue">The exclusive upper bound of the random number to be generated.
		/// <paramref name="maxValue"/> must be greater than or equal to 0.</param>
		/// <returns>A 32-bit signed integer that is greater than or equal to 0, and less than <paramref name="maxValue"/>;
		/// that is, the range of return values may include 0 but not maxValue.
		/// However, if maxValue equals 0, maxValue is returned.</returns>
		/// <remarks>This method avoids <a href="https://zuttobenkyou.wordpress.com/2012/10/18/generating-random-numbers-without-modulo-bias/" target="_blank">modulo bias</a>.</remarks>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="maxValue"/> is less than 0.</exception>
		public async Task<int> Next(int maxValue)
		{
			if (maxValue < 0)
			{
				throw new ArgumentOutOfRangeException("maxValue");
			}
			if (maxValue == 0)
			{
				return 0;
			}
			int quot = int.MaxValue / maxValue;
			int roundup = quot * maxValue;
			while (true)
			{
				int r = await Next();
				if (r <= roundup)
				{
					return r % maxValue;
				}
			}
		}

		/// <summary>
		/// Returns a random 32-bit signed integer that is within a specified range.
		/// </summary>
		/// <param name="minValue">The inclusive lower bound of the random number returned.</param>
		/// <param name="maxValue">The exclusive upper bound of the random number returned.
		/// maxValue must be greater than or equal to minValue.</param>
		/// <returns>A 32-bit signed integer greater than or equal to minValue and less than maxValue;
		/// that is, the range of return values may include minValue but not maxValue.
		/// If minValue equals maxValue, minValue is returned.</returns>
		/// <remarks>This method avoids <a href="https://zuttobenkyou.wordpress.com/2012/10/18/generating-random-numbers-without-modulo-bias/" target="_blank">modulo bias</a>.</remarks>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="maxValue"/> is less than <paramref name="minValue"/>.</exception>
		public async Task<int> Next(int minValue, int maxValue)
		{
			if (maxValue < minValue)
			{
				throw new ArgumentOutOfRangeException("maxValue must be >= minValue");
			}
			if (minValue == maxValue)
			{
				return minValue;
			}
			return await Next(maxValue - minValue) + minValue;
		}

		/// <summary>
		/// Returns a random non-negative signed 64-bit integer.
		/// </summary>
		/// <returns>A 64-bit signed integer that is greater than or equal to 0 and less than <see cref="Int64.MaxValue"/>.</returns>
		/// <remarks>This method was added for compatibility with the .NET 6 Random class.</remarks>
		public async Task<long> NextInt64()
		{
			return BitConverter.ToInt64(await GetBytes(8), 0) & 0x7fffffffffffffff;
		}

		/// <summary>
		/// Returns a random non-negative 64-bit signed integer that is less than an upper limit.
		/// </summary>
		/// <param name="maxValue">The exclusive upper bound of the random number to be generated.
		/// <paramref name="maxValue"/> must be greater than or equal to 0.</param>
		/// <returns>A 64-bit signed integer that is greater than or equal to 0, and less than <paramref name="maxValue"/>;
		/// that is, the range of return values may include 0 but not maxValue.
		/// However, if maxValue equals 0, maxValue is returned.</returns>
		/// <remarks>This method avoids <a href="https://zuttobenkyou.wordpress.com/2012/10/18/generating-random-numbers-without-modulo-bias/" target="_blank">modulo bias</a>.
		/// This method was added for compatibility with the .NET 6 Random class.</remarks>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="maxValue"/> is less than 0.</exception>
		public async Task<long> NextInt64(long maxValue)
		{
			if (maxValue < 0)
			{
				throw new ArgumentOutOfRangeException("maxValue");
			}
			if (maxValue == 0)
			{
				return 0;
			}
			long quot = long.MaxValue / maxValue;
			long roundup = quot * maxValue;
			while (true)
			{
				int r = await Next();
				if (r <= roundup)
				{
					return r % maxValue;
				}
			}
		}

		/// <summary>
		/// Returns an array of random non-negative signed 64-bit integers.
		/// </summary>
		/// <param name="count">The count of integers to return.</param>
		/// <returns>An array of 64-bit signed integers with values greater than or equal to zero and less thatn <see cref="Int64.MaxValue"/>.</returns>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="count"/> is not in the inclusive range 0 to 1000.</exception>
		public async Task<long[]> NextInt64s(int count)
		{
			if (count < 0 || count > MaxLongArrayCount) throw new ArgumentOutOfRangeException($"Valid range is 0 to {MaxLongArrayCount}", nameof(count));
			byte[] bytes = await GetBytes(count * sizeof(long));
			return Enumerable.Range(0, count).Select(n => (long)(BitConverter.ToUInt64(bytes, n * sizeof(long)) & 0x7fffffffffffffff)).ToArray();
		}

		/// <summary>
		/// Returns a random 64-bit signed integer that is within a specified range.
		/// </summary>
		/// <param name="minValue">The inclusive lower bound of the random number returned.</param>
		/// <param name="maxValue">The exclusive upper bound of the random number returned.
		/// <paramref name="maxValue"/> must be greater than or equal to <paramref name="minValue"/>.</param>
		/// <returns>A 64-bit signed integer greater than or equal to <paramref name="minValue"/> and less than <paramref name="minValue"/>;
		/// that is, the range of return values may include minValue but not maxValue.
		/// If minValue equals maxValue, minValue is returned.</returns>
		/// <remarks>This method was added for compatibility with the .NET 6 Random class.</remarks>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="maxValue"/> is less than <paramref name="minValue"/>.</exception>
		public async Task<long> NextInt64(long minValue, long maxValue)
		{
			if (maxValue < minValue)
			{
				throw new ArgumentOutOfRangeException("maxValue must be >= minValue");
			}
			if (minValue == maxValue)
			{
				return minValue;
			}
			return await NextInt64(maxValue - minValue) + minValue;
		}

		/// <summary>
		/// Fills a specified byte array with random bytes.
		/// </summary>
		/// <param name="buffer">A byte array to receive the random bytes.</param>
		public async Task NextBytes(byte[] buffer)
		{
			await bstream.ReadAsync(buffer, 0, buffer.Length);
		}

		// Standard Random --> A double-precision floating point number that is greater than or equal to 0.0, and less than 1.0.

		/// <summary>
		/// Returns a random floating point number in the inclusive range 0 to 1.
		/// </summary>
		/// <returns>A double-precision floating point number in the inclusive range 0 to 1.
		/// <i>Note that the standard Random class excludes the upper limit of 1.0, but this class does not
		/// (although the chance of getting exactly 1 returned is negligle). A fix for this is being considered.</i></returns>
		public async Task<double> NextDouble()
		{
			ulong n = (ulong)(await NextInt64());
			return (double)n / (double)UInt64.MaxValue;
		}

		#endregion

		#region Extra Convenience Methods

		/// <summary>
		/// Returns random bytes.
		/// </summary>
		/// <remarks>This method is for convenience only and is not defined in the .NET Random class.</remarks>
		/// <param name="count">The number of bytes to return.</param>
		/// <returns>An array of random bytes.</returns>
		public async Task<byte[]> GetBytes(int count)
		{
			byte[] buff = new byte[count];
			await bstream.ReadAsync(buff, 0, buff.Length);
			return buff;
		}

		/// <summary>
		/// Returns a random signed 16-bit integer.
		/// </summary>
		/// <remarks>This method is for convenience only and is not defined in the .NET Random class.</remarks>
		/// <returns>A random signed 16-bit integer in the inclusive range <see cref="Int16.MinValue"/> to <see cref="Int16.MaxValue"/>.</returns>
		public async Task<short> NextInt16()
		{
			return BitConverter.ToInt16(await GetBytes(2), 0);
		}

		/// <summary>
		/// Returns a random signed 32-bit integer.
		/// </summary>
		/// <remarks>This method is for convenience only and is not defined in the .NET Random class.</remarks>
		/// <returns>A random signed 32-bit integer in the inclusive range <see cref="Int32.MinValue"/> to <see cref="Int32.MaxValue"/>.</returns>
		public async Task<int> NextInt32()
		{
			return BitConverter.ToInt32(await GetBytes(4), 0);
		}

		#endregion
	}
}
