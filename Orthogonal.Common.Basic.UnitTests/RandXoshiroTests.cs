using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.PRNG;

namespace Orthogonal.Common.Basic.UnitTests;

[TestClass]
public class RandXoroshiroTests : FixtureBase
{
	[TestMethod]
	public void T020_256StarStar_Sample()
	{
		var rand = new RandXoshiro256PlusPlus();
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
