using System;
using static System.Net.Mime.MediaTypeNames;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An implementation of the xoshiro256** PRNG which stores state in 4 x 64-bit numbers.
	/// The authors call it: <i>one of our all-purpose, rock-solid generators. It has excellent(sub-ns) speed,
	/// a state(256 bits) that is large enough for any parallel application, and it passes all tests we are aware of.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// For more information see <a href="https://prng.di.unimi.it/">xoshiro / xoshiro generators and the PRNG shootout</a>.
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) and the expected maximum Next 2147483646 (0x7FFFFFFE).
	/// Looping to find the Int64 limits reached these values:
	/// <pre>
	/// 112,587,838,843 |             63248638 0000000003C518FE |  9223372036763415075 7FFFFFFFFA8DF223
	/// </pre>
	/// </para>
	/// </remarks>
	public class RandXoshiro256StarStar : RandCustomBase
	{
		ulong s0;
		ulong s1;
		ulong s2;
		ulong s3;
		ulong r;

		public RandXoshiro256StarStar()
		{
			s0 = NativeNextUlong();
			s1 = NativeNextUlong();
			s2 = NativeNextUlong();
			s3 = NativeNextUlong();
		}

		public RandXoshiro256StarStar(long seed0, long seed1, long seed2, long seed3)
		{
			s0 = (ulong)seed0;
			s1 = (ulong)seed1;
			s2 = (ulong)seed2;
			s3 = (ulong)seed3;
		}

		public override long NextInt64()
		{
			Step();
			return (long)(r & 0x7fffffffffffffff);
		}

		protected override double SampleCore()
		{
			Step();
			return (r >> 11) * 1.11022302462515654e-16;
		}

		void Step()
		{
			ulong t = s1 << 17;
			s2 ^= s0;
			s3 ^= s1;
			s1 ^= s2;
			s0 ^= s3;
			s2 ^= t;
			s3 = Rotl(s3, 45);
			r = Rotl(s1 * 5, 7) * 9;
		}

		static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));
	}
}
