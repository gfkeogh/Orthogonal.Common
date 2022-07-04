using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class RandXoroshiroTests : FixtureBase
	{
		[TestMethod]
		public void T100_128PlusPlus_Sample()
		{
			var rand = new RandXoroshiro128PlusPlus();
			for (int i = 0; i < 20; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 10).Select(n => $"{rand.Next(),12}"));
				Trace(line);
			}
			for (int i = 0; i < 20; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 6).Select(n => $"{rand.NextInt64(),21}"));
				Trace(line);
			}
		}

		[TestMethod]
		public void T110_256PlusPlus_Sample()
		{
			var rand = new RandXoroshiro256PlusPlus();
			for (int i = 0; i < 20; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 10).Select(n => $"{rand.Next(),12}"));
				Trace(line);
			}
			for (int i = 0; i < 20; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 6).Select(n => $"{rand.NextInt64(),21}"));
				Trace(line);
			}
		}
	}
}
