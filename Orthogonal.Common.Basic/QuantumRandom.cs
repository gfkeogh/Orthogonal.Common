using System;
using System.IO;

// Created by Greg Keogh <gfkeogh@gmail.com> http://www.orthogonal.com.au/computers
// This file is not subject to any copyright restrictions. The author has published
// the project in the public domain in case it may have educational value or assist
// the productivity of other software developers. Please send bug reports, suggestions
// or enhancements to the author.

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A class that mimics the standard <see cref="Random"/> class using random data from the
	/// ANU Quantum Random Number Server as the underlying source of randomness.
	/// Some extra public convenience methods are provided. This class internally uses
	/// a <see cref="BufferedStream"/> which wraps a <see cref="QuantumStream"/> that returns the raw
	/// random data from the web service. Unlike the standard <c>Random</c>, this class
	/// is Disposable because it internally uses a client to a web service.
	/// </summary>
	public sealed class QuantumRandom : IDisposable
	{
		const int MinBufferSize = 128;
		const int MaxBufferSize = 256 * 1024;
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

		public void Dispose()
		{
			bstream.Dispose();
			qstream.Dispose();
		}

		#endregion

		#region Random Method Mimics

		/// <summary>
		/// Returns a nonnegative random number.
		/// </summary>
		/// <returns>A 32-bit signed integer greater than or equal to zero and less than Int32.MaxValue.</returns>
		public int Next()
		{
			while (true)
			{
				int n = BitConverter.ToInt32(GetBytes(4), 0) & 0x7fffffff;
				if (n < int.MaxValue)
				{
					return n;
				}
			}
		}

		/// <summary>
		/// Returns a nonnegative random number less than the specified maximum.
		/// </summary>
		/// <param name="maxValue">The exclusive upper bound of the random number to be generated.
		/// maxValue must be greater than or equal to zero.</param>
		/// <returns>A 32-bit signed integer greater than or equal to zero, and less than maxValue;
		/// that is, the range of return values ordinarily includes zero but not maxValue.
		/// However, if maxValue equals zero, maxValue is returned.</returns>
		/// <remarks>This method avoids <a href="https://zuttobenkyou.wordpress.com/2012/10/18/generating-random-numbers-without-modulo-bias/" target="_blank">modulo bias</a>.</remarks>
		public int Next(int maxValue)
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
				int r = Next();
				if (r <= roundup)
				{
					return r % maxValue;
				}
			}
		}

		/// <summary>
		/// Returns a random number within a specified range.
		/// </summary>
		/// <param name="minValue">The inclusive lower bound of the random number returned.</param>
		/// <param name="maxValue">The exclusive upper bound of the random number returned.
		/// maxValue must be greater than or equal to minValue.</param>
		/// <returns>A 32-bit signed integer greater than or equal to minValue and less than maxValue;
		/// that is, the range of return values includes minValue but not maxValue.
		/// If minValue equals maxValue, minValue is returned.</returns>
		/// <remarks>This method avoids <a href="https://zuttobenkyou.wordpress.com/2012/10/18/generating-random-numbers-without-modulo-bias/" target="_blank">modulo bias</a>.</remarks>
		public int Next(int minValue, int maxValue)
		{
			if (maxValue < minValue)
			{
				throw new ArgumentException("maxValue must be >= minValue");
			}
			if (minValue == maxValue)
			{
				return minValue;
			}
			return Next(maxValue - minValue) + minValue;
		}

		/// <summary>
		/// Fills the elements of a specified array of bytes with random bytes.
		/// </summary>
		/// <param name="buffer">An array of bytes to received the random bytes.</param>
		public void NextBytes(byte[] buffer)
		{
			bstream.Read(buffer, 0, buffer.Length);
		}

		/// <summary>
		/// Returns a random floating point number.
		/// </summary>
		/// <returns>A double-precision floating point number in the inclusive range 0.0 to 1.0.</returns>
		public double NextDouble()
		{
			ulong n = (ulong)NextInt64();
			return (double)n / (double)UInt64.MaxValue;
		}

		#endregion

		#region Extra Convenience Methods

		/// <summary>
		/// Returns random bytes.
		/// </summary>
		/// <param name="count">The number of bytes to return.</param>
		/// <returns>An array of random bytes.</returns>
		public byte[] GetBytes(int count)
		{
			byte[] buff = new byte[count];
			bstream.Read(buff, 0, buff.Length);
			return buff;
		}

		/// <summary>
		/// Returns a random signed 16-bit integer.
		/// </summary>
		/// <returns>A random signed 16-bit integer in the inclusive range Int16.MinValue to Int16.MaxValue.</returns>
		public short NextInt16()
		{
			return BitConverter.ToInt16(GetBytes(2), 0);
		}

		/// <summary>
		/// Returns a random signed 32-bit integer.
		/// </summary>
		/// <returns>A random signed 32-bit integer in the inclusive range Int32.MinValue to Int32.MaxValue.</returns>
		public int NextInt32()
		{
			return BitConverter.ToInt32(GetBytes(4), 0);
		}

		/// <summary>
		/// Returns a random signed 64-bit integer.
		/// </summary>
		/// <returns>A random signed 64-bit integer in the inclusive range Int64.MinValue to Int64.MaxValue.</returns>
		public long NextInt64()
		{
			return BitConverter.ToInt64(GetBytes(8), 0);
		}

		#endregion
	}
}
