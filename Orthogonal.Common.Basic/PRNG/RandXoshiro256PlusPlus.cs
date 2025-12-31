namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An implementation of the xoshiro256++ PRNG which stores state in 4 x 64-bit numbers.
	/// The authors call it: <i>one of our all-purpose, rock-solid generators. It has excellent(sub-ns) speed,
	/// a state(256 bits) that is large enough for any parallel application, and it passes all tests we are aware of.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// For more information see <a href="https://prng.di.unimi.it/">xoshiro / xoshiro generators and the PRNG shootout</a>.
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum value 0 (0x0) and maximum 2147483646 (0x7FFFFFFE).
	/// Looping to find the Int64 limits reached these values:
	/// <pre>
	///            LOOP |                   MINIMUM |                              MAXIMUM |
	/// 227,676,370,856 | 65476086 0000000003E715F6 | 9223372036805982411 7FFFFFFFFD1778CB |
	/// </pre>
	/// </para>
	/// </remarks>
	public class RandXoshiro256PlusPlus : RandCustomBase
	{
		ulong s0;
		ulong s1;
		ulong s2;
		ulong s3;
		ulong r;

		public RandXoshiro256PlusPlus()
		{
			s0 = NativeNextUlong();
			s1 = NativeNextUlong();
			s2 = NativeNextUlong();
			s3 = NativeNextUlong();
		}

		public RandXoshiro256PlusPlus(long seed0, long seed1, long seed2, long seed3)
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
			r = Rotl(s0 + s3, 23) + s0;
			ulong t = s1 << 17;
			s2 ^= s0;
			s3 ^= s1;
			s1 ^= s2;
			s0 ^= s3;
			s2 ^= t;
			s3 = Rotl(s3, 45);
		}

		static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));
	}
}
