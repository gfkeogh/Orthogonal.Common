using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An abstract base class for all custom random number generating classes in this library that are compatible
	/// with the standard <see cref="Random"/> class. Derived classes only need to override the
	/// <c>SampleCore</c> method and all other methods will have correct and expected behaviour.
	/// Other standard methods can be overridden by derived classes if they can implement their functionality in
	/// a superior or more efficient manner.
	/// </summary>
	public abstract class RandCustomBase : Random, IRandom
	{
		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next"]/*'/>
		public override int Next()
		{
			return (int)(SampleCore() * int.MaxValue);
		}

		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next2"]/*'/>
		public override int Next(int minValue, int maxValue)
		{
			if (minValue > maxValue) throw new ArgumentOutOfRangeException($"{nameof(minValue)} {minValue} exceeds {nameof(maxValue)} {maxValue}");
			int max = maxValue - minValue;
			return (int)(SampleCore() * max) + minValue;
		}

		readonly byte[] buff64 = new byte[8];

		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next64"]/*'/>
#if NET8_0_OR_GREATER
		public new virtual long NextInt64()
#else
		public virtual long NextInt64()
#endif
		{
			NextBytes(buff64);
			ulong u = BitConverter.ToUInt64(buff64, 0);
			return (long)(u & 0x7fffffffffffffff);
		}

		/// <include file='RandDocs.xml' path='Docs/Member[@name="NextBytes"]/*'/>
		public override void NextBytes(byte[] bytes)
		{
			for (int i = 0; i < bytes.Length; i++)
			{
				bytes[i] = (byte)(SampleCore() * 256);
			}
		}

		/// <summary>
		/// A helper method that provides random signed 32-bit integers in a specified
		/// range without modulo bias. The method is for the convenience of derived classes
		/// that need to efficiently create random seed values.
		/// </summary>
		protected static int NativeNextInt(int minInclusive, int maxExclusive)
		{
			int len = maxExclusive - minInclusive;
			int quot = int.MaxValue / len;
			int rem = int.MaxValue % len;
			int top = quot * len;
			int x = -1;
			while (x < 0)
			{
				int r = (Guid.NewGuid().GetHashCode() & 0x7fffffff);
				if (r >= top) continue;
				x = (r % len) + minInclusive;
			}
			return x;
		}

		[CLSCompliant(false)]
		protected static ulong NativeNextUlong() => ((ulong)Guid.NewGuid().GetHashCode() << 32) | (uint)Guid.NewGuid().GetHashCode();

		protected override double Sample()
		{
#if DEBUG
			double d = SampleCore();
			System.Diagnostics.Debug.Assert(d >= 0.0 && d < 1.0);
			return d;
#else
			return SampleCore();
#endif
		}

		/// <summary>
		/// Derived classes must override this method to get floating-point numbers in the range [0,1) that
		/// are used internally in other methods.
		/// </summary>
		protected abstract double SampleCore();
	}
}
