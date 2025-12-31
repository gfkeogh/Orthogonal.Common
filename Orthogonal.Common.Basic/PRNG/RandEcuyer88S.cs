using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An enhanced version of the RandEcuyer88 class with the safeguard of a Bays-Durham shuffle (see P.282 of 
	/// <a href="http://www.grad.hr/nastava/gs/prg/NumericalRecipesinC.pdf" target="_blank">NRC - PDF</a>).
	/// <i>The class remains in this library as a historical reference.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// This class uses the same algorithm code as the 88 class, so it suffers from the same slightly defective
	/// behaviour attempting to return continuous Next() values. See the remarks in <see cref="RandEcuyer88"/>.
	/// </para>
	/// <para>
	/// The original 'shuffle' code in this class was translated from the original NRC code and it was terribly
	/// terse in old C coding style. The replacement code is shorter and more readable.
	/// </para>
	/// </remarks>
	[Obsolete("This legacy PRNG algorithm should replaced with a more modern and effective one")]
	public class RandEcuyer88S : RandCustomBase
	{
		const int S1Min = 1;
		const int S1Max = 2147483563;
		const int S2Min = 1;
		const int S2Max = 2147483399;
		const int IMM1 = S1Max - 1;
		const double Uniform = 1.0 / (S1Max - 1);
		const int IA1 = 40014;
		const int IA2 = 40692;
		const int IQ1 = 53668;
		const int IQ2 = 52774;
		const int IR1 = 12211;
		const int IR2 = 3791;
		const int NTAB = 32;
		int[] iv;
		int s1;
		int s2;
		int z;
		int k;

		/// <summary>
		/// Constructs an Ecuyer 1988 shuffle random class with random seed values.
		/// </summary>
		public RandEcuyer88S()
		{
			s1 = NativeNextInt(S1Min, S1Max);
			s2 = NativeNextInt(S2Min, S2Max);
		}

		/// <summary>
		/// Constructs an Ecuyer 1988 shuffle random class with specified seed values.
		/// </summary>
		/// <param name="seed1">Signed Int32 seed 1.</param>
		/// <param name="seed2">Signed Int32 seed 2.</param>
		public RandEcuyer88S(int seed1, int seed2)
		{
			while (seed1 < S1Min) seed1 = seed1 + S1Max - 1;
			while (seed1 >= S1Max) seed1 = seed1 - S1Max + 1;
			while (seed2 < S2Min) seed2 = seed2 + S2Max - 1;
			while (seed2 >= S2Max) seed2 = seed2 - S2Max + 1;
			s1 = seed1;
			s2 = seed2;
		}

		protected override double SampleCore()
		{
			if (iv == null)
			{
				// Fill the shuffle array first time
				iv = new int[NTAB];
				for (int i = 0; i < NTAB; i++)
				{
					Step();
					iv[i] = z;
				}
				Step();
				k = z;
			}
			int ix = k % NTAB;
			k = iv[ix];
			Step();
			iv[ix] = z;
			z = k;
			return (z - 1) * Uniform;
		}

		void Step()
		{
			int q = s1 / IQ1;
			s1 = IA1 * (s1 - IQ1 * q) - IR1 * q;
			if (s1 < 0) s1 += S1Max;
			q = s2 / IQ2;
			s2 = IA2 * (s2 - IQ2 * q) - IR2 * q;
			if (s2 < 0) s2 += S2Max;
			z = s1 - s2;
			if (z < 1) z += IMM1;
		}
	}
}
