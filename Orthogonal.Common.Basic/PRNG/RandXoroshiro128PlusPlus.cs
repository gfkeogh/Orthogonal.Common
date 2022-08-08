using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An implementation of the xoroshiro128++ PRNG which stores state in 4 x 32-bit numbers.
	/// </summary>
	/// <remarks>
	/// <para>
	/// For more information see <a href="https://prng.di.unimi.it/">xoshiro / xoroshiro generators and the PRNG shootout</a>.
	/// </para>
	/// <para>
	/// Long running tests have observed the minimum values Next 0 (0x0) for Core 0.0 and the 
	/// maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999534339.
	/// </para>
	/// </remarks>
	public class RandXoroshiro128PlusPlus : RandCustomBase
	{
		readonly uint[] s = new uint[4];
		uint r;

		public RandXoroshiro128PlusPlus()
		{
			for (int i = 0; i < s.Length; i++)
			{
				s[i] = (uint)Guid.NewGuid().GetHashCode();
			}
		}

		public RandXoroshiro128PlusPlus(int seed0, int seed1, int seed2, int seed3)
		{
			s[0] = (uint)seed0;
			s[1] = (uint)seed1;
			s[2] = (uint)seed2;
			s[3] = (uint)seed3;
			if ((s[0] | s[1] | s[2] | s[3]) == 0)
			{
				s[0] = 1;
			}
		}

		public override long NextInt64()
		{
			Step();
			ulong u1 = (((ulong)r & 0x7fffffff) << 32);
			Step();
			return (long)(u1 + r);
		}

		protected override double SampleCore()
		{
			Step();
			// Note that r is decremented so that it can be zero. Unfortunately it can still
			// produce 1.0 which is not allowed, so it must be manually detected and excluded.
			double d = 1.0;
			while (d == 1.0)
			{
				d = (r - 1) / (double)uint.MaxValue;
			}
			return d;
		}

		void Step()
		{
			r = Rotl(s[0] + s[3], 7) + s[0];
			uint t = s[1] << 9;
			s[2] ^= s[0];
			s[3] ^= s[1];
			s[1] ^= s[2];
			s[0] ^= s[3];
			s[2] ^= t;
			s[3] = Rotl(s[3], 11);
		}

		static uint Rotl(uint x, int k) => (x << k) | (x >> (32 - k));
	}
}
