namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An implementation of the xoshiro512++ PRNG which stores state in 8 x 64-bit numbers.
	/// The authors call it: <i>one of our all-purpose, rock-solid generators. It has excellent(sub-ns) speed,
	/// a state(512 bits) that is large enough for any parallel application, and it passes all tests we are aware of.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// For more information see <a href="https://prng.di.unimi.it/">xoshiro / xoshiro generators and the PRNG shootout</a>.
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum value 0 (0x0) and maximum 2147483646 (0x7FFFFFFE).
	/// Looping to find the Int64 limits reached these values:
	/// <pre>
	///            LOOP |                  MINIMUM |                              MAXIMUM |
	/// 182,856,000,800 | 4872452 00000000004A5904 | 9223372036826588486 7FFFFFFFFE51E546 |
	/// </pre>
	/// </para>
	/// </remarks>
	public class RandXoshiro512PlusPlus : RandCustomBase
	{
		ulong s0;
		ulong s1;
		ulong s2;
		ulong s3;
		ulong s4;
		ulong s5;
		ulong s6;
		ulong s7;
		ulong r;

		public RandXoshiro512PlusPlus()
		{
			s0 = NativeNextUlong();
			s1 = NativeNextUlong();
			s2 = NativeNextUlong();
			s3 = NativeNextUlong();
			s4 = NativeNextUlong();
			s5 = NativeNextUlong();
			s6 = NativeNextUlong();
			s7 = NativeNextUlong();
		}

		public RandXoshiro512PlusPlus(long seed0, long seed1, long seed2, long seed3, long seed4, long seed5, long seed6, long seed7)
		{
			s0 = (ulong)seed0;
			s1 = (ulong)seed1;
			s2 = (ulong)seed2;
			s3 = (ulong)seed3;
			s4 = (ulong)seed4;
			s5 = (ulong)seed5;
			s6 = (ulong)seed6;
			s7 = (ulong)seed7;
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
			r = Rotl(s0 + s2, 17) + s2;
			ulong t = s1 << 11;
			s2 ^= s0;
			s5 ^= s1;
			s1 ^= s2;
			s7 ^= s3;
			s3 ^= s4;
			s4 ^= s5;
			s0 ^= s6;
			s6 ^= s7;
			s6 ^= t;
			s7 = Rotl(s7, 21);
		}

		static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));
	}
}
