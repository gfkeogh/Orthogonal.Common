using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// Piere L'Ecuyer's 1999 LFSR258 generator that combines 5 component 64-bit LFSRs.
	/// <i>The class remains in this library as a historical reference.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// See: <a href="http://www.ams.org/journals/mcom/1999-68-225/S0025-5718-99-01039-X/S0025-5718-99-01039-X.pdf" target="_blank">Tables of Maximally Equidistributed Combined LFSR Generators</a> (PDF).
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) from Core 0.000000000027020 and the 
	/// expected maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999997700.
	/// </para>
	/// <para>
	/// A Core 0.0 is unlikely to be seen because there is a vanishing chance of seeing the limit values of
	/// 0x0000000000000000 and 0xFFFFFFFFFFFFFFFF in a flat random distribution of 64 bit values.
	/// </para>
	/// </remarks>
	[Obsolete("This legacy PRNG algorithm should replaced with a more modern and effective one")]
	public class RandEcuyerLFSR258 : RandCustomBase
	{
		ulong z1, z2, z3, z4, z5, r;

		public RandEcuyerLFSR258()
		{
			z1 = NativeNextUlong();
			z2 = NativeNextUlong();
			z3 = NativeNextUlong();
			z4 = NativeNextUlong();
			z5 = NativeNextUlong();
		}

		public RandEcuyerLFSR258(long seed1, long seed2, long seed3, long seed4, long seed5)
		{
			if (seed1 >= 0 && seed1 <= 1) { seed1 = 2; }
			if (seed2 >= 0 && seed2 <= 511) { seed2 = 512; }
			if (seed3 >= 0 && seed3 <= 4095) { seed3 = 4096; }
			if (seed4 >= 0 && seed4 <= 131071) { seed4 = 131072; }
			if (seed5 >= 0 && seed5 <= 8388607) { seed5 = 8388608; }
			z1 = (ulong)seed1;
			z2 = (ulong)seed2;
			z3 = (ulong)seed3;
			z4 = (ulong)seed4;
			z5 = (ulong)seed5;
		}

		public override long NextInt64()
		{
			Step();
			long n = (long)(r & 0x7fffffffffffffff);
			if (n == int.MaxValue) n = 0L;
			return n;
		}

		protected override double SampleCore()
		{
			double d = 1.0;
			while (d == 1.0)
			{
				Step();
				d = (r >> 11) * 1.11022302462515654e-16;
			}
			return d;
		}

		void Step()
		{
			ulong b = (((z1 << 1) ^ z1) >> 53);
			z1 = (((z1 & 18446744073709551614UL) << 10) ^ b);
			b = (((z2 << 24) ^ z2) >> 50);
			z2 = (((z2 & 18446744073709551104UL) << 5) ^ b);
			b = (((z3 << 3) ^ z3) >> 23);
			z3 = (((z3 & 18446744073709547520UL) << 29) ^ b);
			b = (((z4 << 5) ^ z4) >> 24);
			z4 = (((z4 & 18446744073709420544UL) << 23) ^ b);
			b = (((z5 << 3) ^ z5) >> 33);
			z5 = (((z5 & 18446744073701163008UL) << 8) ^ b);
			r = z1 ^ z2 ^ z3 ^ z4 ^ z5;
		}
	}
}
