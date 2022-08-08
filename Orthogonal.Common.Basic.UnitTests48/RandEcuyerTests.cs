using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.PRNG;

namespace Orthogonal.Common.Basic.UnitTests48
{
	[TestClass]
	public class RandEcuyerTests : FixtureBase
	{
		/// <summary>
		/// Genenerate a 'known' set of random ints for comparison with the 88S output.
		/// Manually compare the lists to verify that the shuffle is working correctly.
		/// </summary>
		[TestMethod]
		public void T010_Ecuyer88_Shuffle_Compare()
		{
			Trace("Ecuyer88 known sequence");
			var rand1 = new RandEcuyer88(1, 1);
			for (int i = 0; i < 32; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 8).Select(n => $"{rand1.Next(),10}"));
				Trace(line);
			}
			Trace("Ecuyer88S known sequence shuffled");
			var rand2 = new RandEcuyer88S(1, 1);
			for (int i = 0; i < 32; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 8).Select(n => $"{rand2.Next(),10}"));
				Trace(line);
			}
		}
	}
}
