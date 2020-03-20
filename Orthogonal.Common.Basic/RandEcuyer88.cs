using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Pierre L'Ecuyer's 1988 random number generator that combines two 32-bit MLCGs
	/// for a period of approximately 10^18. This is the plain original 1988 algorithm
	/// without any safeguards or adjustments like those found in the <see cref="RandEcuyer88S"/> class.
	/// </summary>
	/// <remarks>
	/// The actual limits of the returned double values are:
	/// <list type="bullet">
	/// <item><term>Minimum</term><description>1/2147483563 = 0.00000000046566130574</description></item>
	/// <item><term>Maximum</term><description>2147483562/2147483563 = 0.99999999953433869426</description></item>
	/// </list>
	/// See: <a href="http://www.iro.umontreal.ca/~lecuyer/myftp/papers/cacm88.pdf" _target="blank">Efficient and Portable Combined Random Number Generators</a>
	/// </remarks>
	public sealed class RandEcuyer88
	{
		const int Max1 = 2147483563;
		const int Max2 = 2147483399;
		const double Div = 1.0 / Max1;

		/// <summary>
		/// Constructs an Ecuyer 1988 random class with random seed values.
		/// </summary>
		public RandEcuyer88()
		{
			var rand = new Random(Guid.NewGuid().GetHashCode());
			S1 = rand.Next(1, Max1);
			S2 = rand.Next(1, Max2);
		}

		/// <summary>
		/// Constructs an Ecuyer 1988 random class with specified seed values.
		/// </summary>
		/// <param name="seed1">Seed 1 in the range [1,2147483562].</param>
		/// <param name="seed2">Seed 2 in the range [1,2147483398].</param>
		public RandEcuyer88(int seed1, int seed2)
		{
			if (seed1 < 1 || seed1 >= Max1) { seed1 = 1; }
			if (seed2 < 1 || seed2 >= Max2) { seed2 = 1; }
			S1 = seed1;
			S2 = seed2;
		}

		/// <summary>
		/// Gets the value of internal state value 1.
		/// </summary>
		public int S1 { get; private set; }

		/// <summary>
		/// Gets the value of internal state value 2.
		/// </summary>
		public int S2 { get; private set; }

		/// <summary>
		/// Gets the next double random value.
		/// </summary>
		/// <returns>A random double in the range (0,1).</returns>
		public double NextDouble()
		{
			int q = S1 / 53668;
			S1 = 40014 * (S1 - 53668 * q) - 12211 * q;
			if (S1 < 0) { S1 += Max1; }
			q = S2 / 52774;
			S2 = 40692 * (S2 - 52774 * q) - 3791 * q;
			if (S2 < 0) { S2 += Max1; }
			int z = S1 - S2;
			if (z < 1) { z += (Max1 - 1); }
			return z * Div;
		}
	}
}
