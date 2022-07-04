using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class RandMersenneTests : FixtureBase
	{
		/*
		1000 outputs of genrand_int32()
		  1 | 1067595299  955945823  477289528 4107218783 4228976476 
		  2 | 3344332714 3355579695  227628506  810200273 2591290167 
		... | ...
		199 | 988064871 3515461600 4089077232 2225147448 1249609188 
		200 | 2643151863 3896204135 2416995901 1397735321 3460025646 
		*/

		/// <summary>
		/// See: http://www.math.sci.hiroshima-u.ac.jp/~m-mat/MT/MT2002/CODES/mt19937ar.out
		/// </summary>
		[TestMethod]
		public void Rand_010_Mersenne32()
		{
			uint rand32 = 0U;
			int i;
			int[] init = { 0x123, 0x234, 0x345, 0x456 };
			var twister = new RandMT(init);
			Trace("1000 outputs of RandUint32()\n");
			for (i = 0; i < 1000; i++)
			{
				rand32 = twister.RandUint32();
				Console.Write("{0,10} ", rand32);
				if (i % 5 == 4)
					Console.Write("\n");
			}
			Assert.AreEqual(3460025646U, rand32);
			string showd = null;
			Trace("\n1000 outputs of RandDouble2()\n");
			for (i = 0; i < 1000; i++)
			{
				double d = twister.NextDouble();
				showd = $"{d:F8}";
				Console.Write("{0} ", showd);
				if (i % 5 == 4)
					Console.Write("\n");
			}
			Assert.AreEqual(showd, "0.72157152");
		}

		/// <summary>
		/// See: http://www.math.sci.hiroshima-u.ac.jp/~m-mat/MT/mt19937-64.out.txt
		/// </summary>
		[TestMethod]
		public void Rand_020_Mersenne64()
		{
			ulong rand64 = 0UL;
			int i;
			long[] init = { 0x12345L, 0x23456L, 0x34567L, 0x45678L };
			var twister = new RandMT64(init);
			Trace("1000 outputs of RandUint64()\n");
			for (i = 0; i < 1000; i++)
			{
				rand64 = (ulong)twister.NextInt64();
				Console.Write("{0,20} ", rand64);
				if (i % 5 == 4)
					Console.Write("\n");
			}
			Assert.AreEqual(994412663058993407UL, rand64);
			string showd = null;
			Trace("\n1000 outputs of RandDouble2()\n");
			for (i = 0; i < 1000; i++)
			{
				double d = twister.NextDouble();
				showd = $"{d:F8}";
				Console.Write("{0} ", showd);
				if (i % 5 == 4)
					Console.Write("\n");
			}
			Assert.AreEqual(showd, "0.48600142");
		}

		[TestMethod]
		[TestCategory("Slow")]
		public void Rand_030_Mersenne_Limits()
		{
			var mt = new RandMT64();
			double min = 1.0;
			double max = 0.0;
			for (int i = 0; i < 50000000; i++)
			{
				bool changed = false;
				double d = mt.NextDouble();
				if (d > max)
				{
					changed = true;
					max = d;
				}
				if (d < min)
				{
					changed = true;
					min = d;
				}
				if (changed)
				{
					Trace("{0,9} {1:F20} {2:F20}", i, min, max);
				}
			}
		}
	}
}
