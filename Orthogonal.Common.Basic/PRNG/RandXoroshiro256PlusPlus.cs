using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An implementation of the xoroshiro256++ PRNG which stores state in 4 x 64-bit numbers.
	/// </summary>
	/// <remarks>
	/// <para>
	/// For more information see <a href="https://prng.di.unimi.it/">xoshiro / xoroshiro generators and the PRNG shootout</a>.
	/// </para>
	/// <para>
	/// Long running tests have observed the minimum values Next 0 (0x0) for Core 0.000000000085086 and the 
	/// maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999706094.
	/// </para>
	/// <para>
	/// A Core 0.0 is unlikely to be seen because there is a vanishing chance of seeing the limit values of
	/// 0x0000000000000000 and 0xFFFFFFFFFFFFFFFF in a flat random distribution of 64 bit values.
	/// </para>
	/// </remarks>
	public class RandXoroshiro256PlusPlus : RandCustomBase
	{
		readonly ulong[] s = new ulong[4];
		ulong r;

		public RandXoroshiro256PlusPlus()
		{
			for (int i = 0; i < s.Length; i++)
			{
				s[i] = NativeNextUlong();
			}
		}

		public RandXoroshiro256PlusPlus(long seed0, long seed1, long seed2, long seed3)
		{
			s[0] = (ulong)seed0;
			s[1] = (ulong)seed1;
			s[2] = (ulong)seed2;
			s[3] = (ulong)seed3;
			if ((s[0] | s[1] | s[2] | s[3]) == 0)
			{
				s[0] = 1;
			}
		}

		public override long NextInt64()
		{
			Step();
			return (long)(r & 0x7fffffffffffffff);
		}

		protected override double SampleCore()
		{
			Step();
			return ((ulong)r >> 11) * 1.11022302462515654e-16;
		}

		void Step()
		{
			r = Rotl(s[0] + s[3], 23) + s[0];
			ulong t = s[1] << 17;
			s[2] ^= s[0];
			s[3] ^= s[1];
			s[1] ^= s[2];
			s[0] ^= s[3];
			s[2] ^= t;
			s[3] = Rotl(s[3], 45);
		}

		static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));
	}
}
