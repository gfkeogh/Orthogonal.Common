using System.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Implementation of the Damm decimal check digit algorithm.
	/// See <a href="https://en.wikipedia.org/wiki/Damm_algorithm" target="_blank">Damm algorithm</a>.
	/// </summary>
	/// <remarks>
	/// Note that unlike the Verhoeff algorithm, leading zeroes <b>do not</b> affect the Damm check digit.
	/// So for example 1 -&gt; 13, 01 -&gt; 013, 001 -&gt; 0013.
	/// This behaviour may make <see cref="Verhoeff"/> preferable to Damm in general usage.
	/// </remarks>
	public static class Damm
	{
		static readonly int[,] matrix = new int[,]
		{
			{0, 3, 1, 7, 5, 9, 8, 6, 4, 2},
			{7, 0, 9, 2, 1, 5, 4, 8, 6, 3},
			{4, 2, 0, 6, 8, 7, 1, 3, 5, 9},
			{1, 7, 5, 0, 9, 8, 3, 4, 2, 6},
			{6, 1, 2, 3, 0, 4, 5, 9, 7, 8},
			{3, 6, 7, 4, 2, 0, 9, 5, 8, 1},
			{5, 8, 6, 9, 7, 2, 0, 1, 3, 4},
			{8, 9, 4, 5, 3, 6, 2, 0, 1, 7},
			{9, 4, 3, 8, 6, 1, 7, 2, 0, 5},
			{2, 5, 8, 1, 4, 3, 6, 7, 9, 0}
		};

		/// <summary>
		/// Calculates the Damm checksum digit for a string of numeric characters.
		/// </summary>
		/// <param name="number">The input string of numeric characters.</param>
		/// <returns>A check digit in the range 0-9.</returns>
		public static int CalculateCheckSum(string number)
		{
			int interim = 0;
			foreach (int i in number.Select(c => int.Parse(c.ToString())))
			{
				interim = matrix[interim, i];
			}
			return interim;
		}

		/// <summary>
		/// Generates a Damm checksum digit suffixed string.
		/// </summary>
		/// <param name="number">The input string of numeric characters.</param>
		/// <returns>The input value suffixed with the checksum digit character.</returns>
		public static string GenerateCheckSum(string number)
		{
			return $"{number}{CalculateCheckSum(number)}";
		}

		/// <summary>
		/// Validates a string of numeric characters has a valid Damm checksum digit suffix character.
		/// </summary>
		/// <param name="number">The input string of numeric characters.</param>
		/// <returns>True if the argument value has a valid checksum digit suffix character.</returns>
		public static bool ValidateCheckSum(string number)
		{
			return CalculateCheckSum(number) == 0;
		}
	}
}
