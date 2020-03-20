using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class RandTests : FixtureBase
	{
		/// <summary>
		/// See: http://www.math.sci.hiroshima-u.ac.jp/~m-mat/MT/MT2002/CODES/mt19937ar.out
		/// </summary>
		[TestMethod]
		public void Rand_010_Mersenne32()
		{
			uint rand32 = 0U;
			int i;
			uint[] init = { 0x123, 0x234, 0x345, 0x456 };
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
			double d = 0.0;
			string showd = null;
			Trace("\n1000 outputs of RandDouble2()\n");
			for (i = 0; i < 1000; i++)
			{
				d = twister.RandDouble2();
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
			ulong[] init = { 0x12345UL, 0x23456UL, 0x34567UL, 0x45678UL };
			var twister = new RandMT64(init);
			Trace("1000 outputs of RandUint64()\n");
			for (i = 0; i < 1000; i++)
			{
				rand64 = twister.RandUint64();
				Console.Write("{0,20} ", rand64);
				if (i % 5 == 4)
					Console.Write("\n");
			}
			Assert.AreEqual(994412663058993407UL, rand64);
			double d = 0.0;
			string showd = null;
			Trace("\n1000 outputs of RandDouble2()\n");
			for (i = 0; i < 1000; i++)
			{
				d = twister.RandDouble2();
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
				double d = mt.RandDouble3();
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

		[TestMethod]
		[TestCategory("Slow")]
		public void Rand_040_Ecuyer88_Limits()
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
					Trace("{0,10} {1:F20} {2:F20} {3,11} {4,11}", i, min, max, rand.S1, rand.S2);
				}
			}
		}

		[TestMethod]
		[TestCategory("Slow")]
		public void Rand_050_Ecuyer88S_Limits()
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
					Trace("{0,10} {1:F20} {2:F20} {3,11} {4,11}", i, min, max, rand.S1, rand.S2);
				}
			}
		}

		[TestMethod]
		public void Rand_100_Quantum_Basic()
		{
			using (var qr = new QuantumRandom())
			{
				int i32 = qr.Next();
				Trace("Next ............... {0,12} {0:x8}", i32);
				Assert.IsTrue(i32 >= 0 && i32 < int.MaxValue);

				i32 = qr.Next(10);
				Trace("Next(10) ........... {0,12} {0:x8}", i32);
				Assert.IsTrue(i32 >= 0 && i32 < 10);
				int[] ints = Enumerable.Range(0, 30).Select(n => qr.Next(10)).ToArray();
				Trace(string.Join(",", ints.Select(n => n.ToString())));

				i32 = qr.Next(1000, 1010);
				Trace("Next(1000,1010) .... {0,12} {0:x8}", i32);
				Assert.IsTrue(i32 >= 1000 && i32 < 1010);
				ints = Enumerable.Range(0, 1000).Select(n => qr.Next(1000, 1010)).ToArray();
				Trace(string.Join(",", ints.Take(20).Select(n => n.ToString())));
				Assert.IsTrue(ints.Min() == 1000);
				Assert.IsTrue(ints.Max() == 1009);

				short i16 = qr.NextInt16();
				Trace("NextInt16 .......... {0,12} {0:x4}", i16);
				Assert.IsTrue(i16 >= short.MinValue && i16 < short.MaxValue);

				i32 = qr.NextInt32();
				Trace("NextInt32 .......... {0,12} {0:x8}", i32);
				Assert.IsTrue(i32 >= int.MinValue && i32 < int.MaxValue);

				long i64 = qr.NextInt64();
				Trace("NextInt64 .......... {0} {0:x16}", i64);
				Assert.IsTrue(i64 >= long.MinValue && i64 < long.MaxValue);

				double d = qr.NextDouble();
				Trace("NextDouble ......... {0}", d);
				Assert.IsTrue(d >= 0.0 && d <= 1.0);

				byte[] buff = qr.GetBytes(16);
				Trace("GetBytes(16) ....... {0}", BitConverter.ToString(buff).Replace("-", ""));
			}
		}

		[TestMethod]
		public void Rand_110_Quantum_Count_Exceed()
		{
			try
			{
				using (var qrand = new QuantumRandom(257 * 1024))
				{
					long n = qrand.NextInt64();
					Trace("{0:x8} {0}", n);
				}
			}
			catch (ArgumentOutOfRangeException ex)
			{
				Trace(ex.Message);
				Assert.IsTrue(ex.Message.StartsWith("Valid range is 128 to 262144"));
			}
		}

		[TestMethod]
		public void Rand_120_Quantum_Buffering()
		{
			using (var qr = new QuantumRandom())
			{
				// These calls should cause a default 1024 buffer to be read
				int i = qr.NextInt32();
				Trace("i = {0} (first time)", i);
				byte[] buff = qr.GetBytes(400);
				Trace("Got 400 bytes");
				Assert.AreEqual(400, buff.Length);
				// The next call should cause a larger buffer read.
				// Unfortunately you can't trace what's going on inside
				// the buffered stream without putting a trace line in
				// the quantum stream.
				buff = qr.GetBytes(4321);
				Trace("Got 4321 bytes");
				Assert.AreEqual(4321, buff.Length);
				i = qr.NextInt32();
				Trace("i = {0} (second time)", i);
			}
		}

		[TestMethod]
		[TestCategory("Slow")]
		public void Rand_130_Quantum_Double_Limits()
		{
			using (var qr = new QuantumRandom(256 * 1024))
			{
				double min = 1.0;
				double max = 0.0;
				for (int i = 0; i < 100000; i++)        // This results in 4 service calls of 256KB
				{
					bool changed = false;
					double d = qr.NextDouble();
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
						Trace("{0,8} {1:F20} {2:F20}", i, min, max);
					}
				}
			}
		}

		[TestMethod]
		public void Rand_140_Quantum_Stream_Bars()
		{
			using (var qs = new QuantumStream())
			{
				byte[] buff = new byte[16 * 1024];
				qs.Read(buff, 0, buff.Length);
				var query = buff.GroupBy(b => b).Select(x => new { Val = x.Key, Count = x.Count() }).OrderBy(x => x.Val).ToArray();
				foreach (var x in query)
				{
					string bar = new string('*', x.Count);
					Trace($"{x.Val,3} {x.Count,4} {bar}");
				}
			}
		}

		[TestMethod]
		public void Rand_150_ISAAC()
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
			for (int i = 0; i < 20; i++)
			{
				byte[] buff = isaac.NextBytes(100);
				Trace(BitConverter.ToString(buff).Replace("-", ""));
			}
			int[] samples = Enumerable.Range(0, 100000).Select(n => (isaac.Next() & 0x7fffffff) % 10).ToArray();
			var q1 = samples.GroupBy(s => s % 10).Select(x => new { N = x.Key, Count = x.Count() });
			foreach (var x in q1)
			{
				string bar = new string('*', x.Count/100);
				Trace($"{x.N,2} {x.Count,6} {bar}");
			}
		}
	}
}
