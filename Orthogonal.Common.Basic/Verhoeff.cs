using System.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Implementation of the
	/// <a href="https://en.wikipedia.org/wiki/Verhoeff_algorithm" target="_blank">Verhoeff decimal check digit algorithm</a>.
	/// </summary>
	/// <remarks>
	/// Note that unlike the <see cref="Damm"/> algorithm, leading zeroes <b>do</b> affect the Verhoeff check digit.
	/// So for example 1 -&gt; 15, 01 -&gt; 010, 001 -&gt; 0018.
	/// This behaviour may make Verhoeff preferable to Damm in general usage.
	/// </remarks>
	public static class Verhoeff
	{
		static readonly int[,] d = new int[,]			// The multiplication table
		{
			{0, 1, 2, 3, 4, 5, 6, 7, 8, 9},
			{1, 2, 3, 4, 0, 6, 7, 8, 9, 5},
			{2, 3, 4, 0, 1, 7, 8, 9, 5, 6},
			{3, 4, 0, 1, 2, 8, 9, 5, 6, 7},
			{4, 0, 1, 2, 3, 9, 5, 6, 7, 8},
			{5, 9, 8, 7, 6, 0, 4, 3, 2, 1},
			{6, 5, 9, 8, 7, 1, 0, 4, 3, 2},
			{7, 6, 5, 9, 8, 2, 1, 0, 4, 3},
			{8, 7, 6, 5, 9, 3, 2, 1, 0, 4},
			{9, 8, 7, 6, 5, 4, 3, 2, 1, 0}
		};

		static readonly int[,] p = new int[,]			// The permutation table
		{
			{0, 1, 2, 3, 4, 5, 6, 7, 8, 9},
			{1, 5, 7, 6, 2, 8, 3, 0, 9, 4},
			{5, 8, 0, 3, 7, 9, 6, 1, 4, 2},
			{8, 9, 1, 6, 0, 4, 3, 5, 2, 7},
			{9, 4, 5, 3, 1, 2, 6, 8, 7, 0},
			{4, 2, 8, 6, 5, 7, 3, 9, 0, 1},
			{2, 7, 9, 3, 8, 0, 6, 4, 1, 5},
			{7, 0, 4, 6, 9, 1, 3, 2, 5, 8}
		};

		static readonly int[] inv = { 0, 4, 3, 2, 1, 5, 6, 7, 8, 9 };    // Inverse table

		/// <summary>
		/// Calculates the Verhoeff checksum digit for a string of numeric characters.
		/// </summary>
		/// <param name="number">The input string of numeric characters.</param>
		/// <returns>A check digit in the range 0-9.</returns>
		/// <example>
		/// <code language="cs">
		/// int c = Verhoeff.CalculateCheckSum("12345");
		/// Console.WriteLine($"Check digit is {c}");
		/// // Check digit is 1
		/// </code>
		/// </example>
		public static int CalculateCheckSum(string number)
		{
			int c = 0;
			int[] revarr = StringToReversedIntArray(number);
			for (int i = 0; i < revarr.Length; i++)
			{
				c = d[c, p[((i + 1) % 8), revarr[i]]];
			}
			return inv[c];
		}

		/// <summary>
		/// Generates a Verhoeff checksum digit suffixed string.
		/// </summary>
		/// <param name="number">The input string of numeric characters.</param>
		/// <returns>The input value suffixed with the checksum digit character.</returns>
		/// <example>
		/// <code language="cs">
		/// string s = Verhoeff.GenerateCheckSum("12345");
		/// Console.WriteLine($"Checked string is '{s}'");
		/// // Checked string is '123451'
		/// </code>
		/// </example>
		public static string GenerateCheckSum(string number)
		{
			return $"{number}{CalculateCheckSum(number)}";
		}

		/// <summary>
		/// Validates a string of numeric characters has a valid Verhoeff checksum digit suffix character.
		/// </summary>
		/// <param name="number">The input string of numeric characters.</param>
		/// <returns>True if the argument value has a valid checksum digit suffix character.</returns>
		/// <example>
		/// <code language="cs">
		/// bool ok = Verhoeff.ValidateCheckSum("123451");
		/// Console.WriteLine($"123451 checks {ok}");
		/// ok = Verhoeff.ValidateCheckSum("12345");
		/// Console.WriteLine($"12345 checks {ok}");
		/// // 123451 checks True
		/// // 12345 checks False
		/// </code>
		/// </example>
		public static bool ValidateCheckSum(string number)
		{
			int c = 0;
			int[] revarr = StringToReversedIntArray(number);
			for (int i = 0; i < revarr.Length; i++)
			{
				c = d[c, p[(i % 8), revarr[i]]];
			}
			return c == 0;
		}

		static int[] StringToReversedIntArray(string num)
		{
			return num.Select(c => int.Parse(c.ToString())).Reverse().ToArray();
		}
	}
}
