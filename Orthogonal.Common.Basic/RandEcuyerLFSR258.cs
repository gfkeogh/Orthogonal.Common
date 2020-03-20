using System;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Piere L'Ecuyer's 1999 LFSR258 generator that combines 5 component 64-bit LFSRs.
	/// See: <a href="http://www.ams.org/journals/mcom/1999-68-225/S0025-5718-99-01039-X/S0025-5718-99-01039-X.pdf" target="_blank">Tables of Maximally Equidistributed Combined LFSR Generators</a> (PDF).
	/// </summary>
	public sealed class RandEcuyerLFSR258
	{
		ulong z1, z2, z3, z4, z5;

		public RandEcuyerLFSR258()
		{
			var rand = new Random(Guid.NewGuid().GetHashCode());
			byte[] buff = new byte[40];
			rand.NextBytes(buff);
			z1 = BitConverter.ToUInt64(buff, 0);
			z2 = BitConverter.ToUInt64(buff, 8);
			z3 = BitConverter.ToUInt64(buff, 16);
			z4 = BitConverter.ToUInt64(buff, 24);
			z5 = BitConverter.ToUInt64(buff, 32);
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

		public double NextDouble()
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
			ulong r = z1 ^ z2 ^ z3 ^ z4 ^ z5;
			return (double)r / ulong.MaxValue;
		}
	}
}
