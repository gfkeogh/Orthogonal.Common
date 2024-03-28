using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// Pierre L'Ecuyer's 1999 MRG63k3a random number generator.
	/// <i>The class remains in this library as a historical reference.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// See: Good Parameter Sets for Combined Multiple Recursive Random Number Generators.
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) from Core 0.000000000270468 and the 
	/// expected maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999924479.
	/// </para>
	/// <para>
	/// A Core 0.0 is unlikely to be seen because there is a vanishing chance of seeing the limit values of
	/// 0x0000000000000000 and 0xFFFFFFFFFFFFFFFF in a flat random distribution of 64 bit values.
	/// </para>
	/// </remarks>
	[Obsolete("This legacy PRNG algorithm should replaced with a more modern and effective one")]
	public class RandEcuyerMRG63k3a : RandCustomBase
	{
		const long M1 = 9223372036854769163L;
		const long M2 = 9223372036854754679L;
		const long A12 = 1754669720L;
		const long Q12 = 5256471877L;
		const long R12 = 251304723L;
		const long A13n = 3182104042L;
		const long Q13 = 2898513661L;
		const long R13 = 394451401L;
		const long A21 = 31387477935L;
		const long Q21 = 293855150L;
		const long R21 = 143639429L;
		const long A23n = 6199136374L;
		const long Q23 = 1487847900L;
		const long R23 = 985240079L;
		const double Div = 1.0 / M1;
		long h, p12, p13, p21, p23;
		long s10;
		long s11;
		long s12;
		long s20;
		long s21;
		long s22;

		public RandEcuyerMRG63k3a()
		{
			static long Seed64(long max)
			{
				long? s = null;
				while (s == null)
				{
					ulong i = (uint)Guid.NewGuid().GetHashCode();
					ulong j = (uint)Guid.NewGuid().GetHashCode();
					ulong k = (i << 32) | j;
					long m = (long)(k & 0x7fffffffffffffff);
					if (m < 1 || m >= max) continue;
					s = m;
				}
				return s.Value;
			}
			s10 = Seed64(M1);
			s11 = Seed64(M1);
			s12 = Seed64(M1);
			s20 = Seed64(M2);
			s21 = Seed64(M2);
			s22 = Seed64(M2);
		}

		public RandEcuyerMRG63k3a(long seed10, long seed11, long seed12, long seed20, long seed21, long seed22)
		{
			if (seed10 < 1L || seed10 >= M1) { seed10 = 1L; }
			if (seed11 < 1L || seed11 >= M1) { seed11 = 1L; }
			if (seed12 < 1L || seed12 >= M1) { seed12 = 1L; }
			if (seed20 < 1L || seed20 >= M2) { seed20 = 1L; }
			if (seed21 < 1L || seed21 >= M2) { seed21 = 1L; }
			if (seed22 < 1L || seed22 >= M2) { seed22 = 1L; }
			this.s10 = seed10;
			this.s11 = seed11;
			this.s12 = seed12;
			this.s20 = seed20;
			this.s21 = seed21;
			this.s22 = seed22;
		}

		protected override double SampleCore()
		{
			// ---------- Component 1 ----------
			h = s10 / Q13;
			p13 = A13n * (s10 - h * Q13) - h * R13;
			h = s11 / Q12;
			p12 = A12 * (s11 - h * Q12) - h * R12;
			if (p13 < 0) { p13 += M1; }
			if (p12 < 0) { p12 += M1 - p13; }
			else { p12 -= p13; }
			if (p12 < 0) { p12 += M1; }
			s10 = s11;
			s11 = s12;
			s12 = p12;
			// ---------- Component 2 ----------
			h = s20 / Q23;
			p23 = A23n * (s20 - h * Q23) - h * R23;
			h = s22 / Q21;
			p21 = A21 * (s22 - h * Q21) - h * R21;
			if (p23 < 0) { p23 += M2; }
			if (p21 < 0) { p21 += M2 - p23; }
			else { p21 -= p23; }
			if (p21 < 0) { p21 += M2; }
			s20 = s21;
			s21 = s22;
			s22 = p21;
			// ---------- Combine ----------
			long z = p12 - p21;
			if (z < 1) z += M1;
			return (z - 1) * Div;
		}
	}
}
