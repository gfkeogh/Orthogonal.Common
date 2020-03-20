using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// An enhanced version of the RandEcuyer88 class with the safeguard of a
	/// Bayes-Durham shuffle (see P.282 of NRC). This class has the same range
	/// limits and public members as the <see cref="RandEcuyer88"/> class.
	/// </summary>
	public sealed class RandEcuyer88S
	{
		const int IM1 = 2147483563;
		const int IM2 = 2147483399;
		const int IMM1 = IM1 - 1;
		const int IA1 = 40014;
		const int IA2 = 40692;
		const int IQ1 = 53668;
		const int IQ2 = 52774;
		const int IR1 = 12211;
		const int IR2 = 3791;
		const int NTAB = 32;
		const double NDIV = 1 + (double)IMM1 / NTAB;
		const double Div = 1.0 / IM1;
		int[] iv;

		public RandEcuyer88S()
		{
			var rand = new Random(Guid.NewGuid().GetHashCode());
			S1 = -1 * rand.Next(1, IM1);
			S2 = rand.Next(1, IM2);
		}

		public RandEcuyer88S(int seed1, int seed2)
		{
			if (seed1 < 1 || seed1 >= IM1) { seed1 = 1; }
			if (seed2 < 1 || seed2 >= IM2) { seed2 = 1; }
			S1 = -1 * seed1;
			S2 = seed2;
		}

		public int S1 { get; private set; }

		public int S2 { get; private set; }

		public double NextDouble()
		{
			int j, k, iy = 0;
			if (S1 <= 0)
			{
				iv = new int[NTAB];
				S1 = -S1;
				for (j = NTAB + 7; j >= 0; j--)
				{
					k = S1 / IQ1;
					S1 = IA1 * (S1 - k * IQ1) - k * IR1;
					if (S1 < 0) { S1 += IM1; }
					if (j < NTAB) { iv[j] = S1; }
				}
				iy = iv[0];
			}
			k = S1 / IQ1;
			S1 = IA1 * (S1 - k * IQ1) - k * IR1;
			if (S1 < 0) { S1 += IM1; }
			k = S2 / IQ2;
			S2 = IA2 * (S2 - k * IQ2) - k * IR2;
			if (S2 < 0) { S2 += IM2; }
			j = (int)(iy / NDIV);
			iy = iv[j] - S2;
			iv[j] = S2;
			if (iy < 1) { iy += IMM1; }
			return iy * Div;
		}
	}
}
