using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class RandEcuyerTests : FixtureBase
	{
		/// <summary>
		/// Genenerate a 'known' set of random ints for comparison with the 88S output.
		/// </summary>
		[TestMethod]
		public void T100_Ecuyer88_Shuffle_Compare()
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

		[TestMethod]
		[TestCategory("Slow")]
		public void T200_Ecuyer88_Limits()
		{
			var rand = new RandEcuyer88();
			double d1 = rand.NextDouble();
			Trace("{0}", d1);
			rand = new RandEcuyer88();
			double d2 = rand.NextDouble();
			Trace("{0}", d2);
			Assert.AreNotEqual(d1, d2);
			rand = new RandEcuyer88(1, 1);
			d1 = rand.NextDouble();
			Trace("{0}", d1);
			rand = new RandEcuyer88(1, 1);
			d2 = rand.NextDouble();
			Trace("{0}", d2);
			Assert.AreEqual(d1, d2);
			rand = new RandEcuyer88();
			double min = 1.0;
			double max = 0.0;
			for (long i = 0; i < 200000000; i++)
			{
				double d = rand.NextDouble();
				bool changed = false;
				if (d < min) { min = d; changed = true; }
				if (d > max) { max = d; changed = true; }
				if (changed)
				{
					Trace("{0,10} {1:F20} {2:F20}", i, min, max);
				}
			}
		}


		[TestMethod]
		[TestCategory("Slow")]
		public void T300_Ecuyer88S_Limits()
		{
			var rand = new RandEcuyer88S();
			double d1 = rand.NextDouble();
			Trace("{0}", d1);
			rand = new RandEcuyer88S();
			double d2 = rand.NextDouble();
			Trace("{0}", d2);
			Assert.AreNotEqual(d1, d2);
			rand = new RandEcuyer88S(1, 1);
			d1 = rand.NextDouble();
			Trace("{0}", d1);
			rand = new RandEcuyer88S(1, 1);
			d2 = rand.NextDouble();
			Trace("{0}", d2);
			Assert.AreEqual(d1, d2);
			rand = new RandEcuyer88S();
			double min = 1.0;
			double max = 0.0;
			for (long i = 0; i < 200000000; i++)
			{
				double d = rand.NextDouble();
				bool changed = false;
				if (d < min) { min = d; changed = true; }
				if (d > max) { max = d; changed = true; }
				if (changed)
				{
					Trace("{0,10} {1:F20} {2:F20}", i, min, max);
				}
			}
		}
	}
}
