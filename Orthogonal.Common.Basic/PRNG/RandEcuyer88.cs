using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// Pierre L'Ecuyer's 1988 random number generator that combines two 32-bit MLCGs
	/// for a period of approximately 10<sup>18</sup>. This is the plain original 1988 algorithm
	/// without any safeguards or adjustments like those found in the <see cref="RandEcuyer88S"/> class.
	/// <i>The class remains in this library as a historical reference.</i>
	/// </summary>
	/// <remarks>
	/// <para>
	/// This class is included in the library for historical reference. In 1988 it demonstrated the innovative
	/// technique of combining LGCs with different periods to create a maximal combined generator. Unfortunately,
	/// the internal state is a (large) subset of all possible positive Int32 values, so it generates uniform
	/// random numbers that cannot generate all possible 32-bit integer values through the standard
	/// <see cref="System.Random.Next()"/> method. See the following notes. The class should not be used in practise
	/// because modern efficient and better behaved replacements are available.
	/// </para>
	/// <para>
	/// The internal generated 'z' value only takes value from 0 to 2147483561 inclusive, which is 86 less than the number of
	/// possible postitive Int32. This means that when the state is converted to a double and multiplied by Int32.MaxValue
	/// then some Int32 values cannot be produced. Experiments show for example that 25264513 and 50529026 will not be produced,
	/// and somewaht confusingly, neither is expected top Next() value 2147483646 0x7FFFFFFE (max int 2147483647 0x7FFFFFFF is impossible by design).
	/// The range of Int32 produced by <see cref="System.Random.Next(int)"/> will therefore be from 0 to 2147483645 0x7FFFFFFD
	/// inclusive with some unproducable numbers evenly distributed through the range.
	/// </para>
	/// <para>
	/// See: <a href="http://www.iro.umontreal.ca/~lecuyer/myftp/papers/cacm88.pdf" _target="blank">Efficient and Portable Combined Random Number Generators</a>
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) from Core 0.0 and the 
	/// maximum Next 2147483645 (0x7FFFFFFD) from Core 0.999999999534339.
	/// </para>
	/// </remarks>
	[Obsolete("This legacy PRNG algorithm should replaced with a more modern and effective one")]
	public sealed class RandEcuyer88 : RandCustomBase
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
		int s1;
		int s2;

		/// <summary>
		/// Constructs an Ecuyer 1988 random class with random seed values.
		/// </summary>
		public RandEcuyer88()
		{
			s1 = NativeNextInt(S1Min, S1Max);
			s2 = NativeNextInt(S2Min, S2Max);
		}

		/// <summary>
		/// Constructs an Ecuyer 1988 random class with specified seed values.
		/// </summary>
		/// <param name="seed1">Signed Int32 seed 1.</param>
		/// <param name="seed2">Signed Int32 seed 2.</param>
		public RandEcuyer88(int seed1, int seed2)
		{
			while (seed1 < S1Min) seed1 = seed1 + S1Max - 1;
			while (seed1 >= S1Max) seed1 = seed1 - S1Max + 1;
			while (seed2 < S2Min) seed2 = seed2 + S2Max - 1;
			while (seed2 >= S2Max) seed2 = seed2 - S2Max + 1;
			s1 = seed1;
			s2 = seed2;
		}

		/// <summary>
		/// NOTE: The minimum 'z' value 1 and the maximum 2147483562 have been observed.
		/// </summary>
		protected override double SampleCore()
		{
			int q = s1 / IQ1;
			s1 = IA1 * (s1 - IQ1 * q) - IR1 * q;
			if (s1 < 0) s1 += S1Max;
			q = s2 / IQ2;
			s2 = IA2 * (s2 - IQ2 * q) - IR2 * q;
			if (s2 < 0) s2 += S2Max;
			int z = s1 - s2;
			if (z < 1) z += IMM1;
			return (z - 1) * Uniform;   // TODO Why does Ecuyer 88 return Next max 0x7FFFFFFD instead of the expected 0x7FFFFFFE ?
		}
	}
}
