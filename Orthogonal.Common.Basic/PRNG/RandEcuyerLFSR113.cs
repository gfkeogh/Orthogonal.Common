using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// Piere L'Ecuyer's 1999 LFSR113 generator that combines 4 component 32-bit LFSRs.
	/// <i>The class remains in this library as a historical reference.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) and Core 0.0 and the 
	/// expected maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999534339.
	/// </para>
	/// <para>
	/// See: <a href="http://www.ams.org/journals/mcom/1999-68-225/S0025-5718-99-01039-X/S0025-5718-99-01039-X.pdf" target="_blank">Tables of Maximally Equidistributed Combined LFSR Generators</a> (PDF).
	/// </para>
	/// </remarks>
	[Obsolete("This legacy PRNG algorithm should replaced with a more modern and effective one")]
	public class RandEcuyerLFSR113 : RandCustomBase
	{
		uint z1, z2, z3, z4, r;

		public RandEcuyerLFSR113()
		{
			z1 = (uint)NativeNextInt(2, int.MaxValue);
			z2 = (uint)NativeNextInt(8, int.MaxValue);
			z3 = (uint)NativeNextInt(16, int.MaxValue);
			z4 = (uint)NativeNextInt(128, int.MaxValue);
		}

		public RandEcuyerLFSR113(int seed1, int seed2, int seed3, int seed4)
		{
			if (seed1 >= 0 && seed1 <= 1) { seed1 = 2; }
			if (seed2 >= 0 && seed2 <= 7) { seed2 = 8; }
			if (seed3 >= 0 && seed3 <= 15) { seed3 = 16; }
			if (seed4 >= 0 && seed4 <= 127) { seed4 = 128; }
			z1 = (uint)seed1;
			z2 = (uint)seed2;
			z3 = (uint)seed3;
			z4 = (uint)seed4;
		}

		public override long NextInt64()
		{
			Step();
			uint u1 = r ^ 0x7fffffff;
			Step();
			uint u2 = r;
			return ((long)u1 << 32) + u2;
		}

		protected override double SampleCore()
		{
			Step();
			return (double)r / uint.MaxValue;
		}

		void Step()
		{
			uint b = (((z1 << 6) ^ z1) >> 13);
			z1 = (((z1 & 4294967294) << 18) ^ b);
			b = (((z2 << 2) ^ z2) >> 27);
			z2 = (((z2 & 4294967288) << 2) ^ b);
			b = (((z3 << 13) ^ z3) >> 21);
			z3 = (((z3 & 4294967280) << 7) ^ b);
			b = (((z4 << 3) ^ z4) >> 12);
			z4 = (((z4 & 4294967168) << 13) ^ b);
			r = z1 ^ z2 ^ z3 ^ z4;
		}
	}
}
