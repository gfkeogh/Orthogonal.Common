using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class RandIsaacTests : FixtureBase
	{
		[TestMethod]
		public void T100_Mixture()
		{
			Random rand = new Random();
			int[] seed = Enumerable.Range(0, RandIsaac.SIZE).Select(n => rand.Next()).ToArray();
			var isaac = new RandIsaac(seed);
			for (int i = 0; i < 20; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 10).Select(n => isaac.Next().ToString("x8")));
				Trace(line);
			}
			for (int i = 0; i < 20; i++)
			{
				string line = string.Join(" ", Enumerable.Range(0, 10).Select(n => isaac.NextDouble().ToString("F16")));
				Trace(line);
			}
			byte[] buff = new byte[20];
			for (int i = 0; i < 20; i++)
			{
				isaac.NextBytes(buff);
				Trace(BitConverter.ToString(buff).Replace("-", ""));
			}
			int[] samples = Enumerable.Range(0, 100000).Select(n => (isaac.Next()) % 10).ToArray();
			var q1 = samples.GroupBy(s => s % 10).Select(x => new { N = x.Key, Count = x.Count() });
			foreach (var x in q1)
			{
				string bar = new string('*', x.Count / 100);
				Trace($"{x.N,2} {x.Count,6} {bar}");
			}
			double min = 1.0;
			double max = 0.0;
			for (int i = 0; i < 500_000_000; i++)
			{
				double d = isaac.NextDouble();
				bool changed = false;
				if (d < min)
				{
					min = d;
					changed = true;
				}
				if (d > max)
				{
					max = d;
					changed = true;
				}
				if (changed)
				{
					Trace($"{i,10} {min:F16} {max:F16}");
				}
			}
		}
	}
}
