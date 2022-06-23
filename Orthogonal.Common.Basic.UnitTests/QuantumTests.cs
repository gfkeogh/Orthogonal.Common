using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class QuantumTests : FixtureBase
	{
		[TestMethod]
		public async Task Rand_100_Quantum_Basic()
		{
			using var qr = new QuantumRandom();
			int i32 = await qr.Next();
			Trace("Next ............... {0,12} {0:x8}", i32);
			Assert.IsTrue(i32 >= 0 && i32 < int.MaxValue);

			i32 = await qr.Next(10);
			Trace("Next(10) ........... {0,12} {0:x8}", i32);
			Assert.IsTrue(i32 >= 0 && i32 < 10);
			//int[] ints = Enumerable.Range(0, 30).Select(n => qr.Next(10)).ToArray();
			//Trace(string.Join(",", ints.Select(n => n.ToString())));

			i32 = await qr.Next(1000, 1010);
			Trace("Next(1000,1010) .... {0,12} {0:x8}", i32);
			Assert.IsTrue(i32 >= 1000 && i32 < 1010);
			//ints = Enumerable.Range(0, 1000).Select(n => qr.Next(1000, 1010)).ToArray();
			//Trace(string.Join(",", ints.Take(20).Select(n => n.ToString())));
			//Assert.IsTrue(ints.Min() == 1000);
			//Assert.IsTrue(ints.Max() == 1009);

			short i16 = await qr.NextInt16();
			Trace("NextInt16 .......... {0,12} {0:x4}", i16);
			Assert.IsTrue(i16 >= short.MinValue && i16 < short.MaxValue);

			i32 = await qr.NextInt32();
			Trace("NextInt32 .......... {0,12} {0:x8}", i32);
			Assert.IsTrue(i32 >= int.MinValue && i32 < int.MaxValue);

			long i64 = await qr.NextInt64();
			Trace("NextInt64 .......... {0} {0:x16}", i64);
			Assert.IsTrue(i64 >= long.MinValue && i64 < long.MaxValue);

			double d = await qr.NextDouble();
			Trace("NextDouble ......... {0}", d);
			Assert.IsTrue(d >= 0.0 && d <= 1.0);

			byte[] buff = await qr.GetBytes(16);
			Trace("GetBytes(16) ....... {0}", BitConverter.ToString(buff).Replace("-", ""));
		}

		[TestMethod]
		public async Task Rand_104_Quantum_Array_Timing()
		{
			using var qr = new QuantumRandom(1024);
			var watch = new Stopwatch();
			async Task TimeRun(int count)
			{
				watch.Restart();
				int[] nums = await qr.NextInts(count);
				System.Diagnostics.Trace.WriteLine($"Random int length {count} [{watch.Elapsed.TotalSeconds:F2}]");
				await Task.Delay(500);
			}
			await TimeRun(5);
			await TimeRun(10);
			await TimeRun(20);
			await TimeRun(50);
			await TimeRun(100);
			await TimeRun(200);
			await TimeRun(500);
			await TimeRun(1000);
			await TimeRun(2000);
			/*
				#### --> ReadAsync(#1024,0,1024) [2.442]
				Random int length 5 [2.48]
				Random int length 10 [0.00]
				Random int length 20 [0.00]
				Random int length 50 [0.00]
				Random int length 100 [0.00]
				#### --> ReadAsync(#1024,0,1024) [2.219]
				Random int length 200 [2.22]
				#### --> ReadAsync(#2000,508,1492) [3.019]
				Random int length 500 [3.02]
				#### --> ReadAsync(#4000,0,4000) [8.026]
				Random int length 1000 [8.03]
				#### --> ReadAsync(#8000,0,8000) [16.034]
				Random int length 2000 [16.04]
			*/
		}

		[TestMethod]
		public void Rand_110_Quantum_Count_Exceed()
		{
			var ex = Assert.ThrowsException<ArgumentOutOfRangeException>(() => new QuantumRandom(257 * 1024));
			Assert.AreEqual("Valid range is 128 to 262144 (Parameter 'bufferSize')", ex.Message);
		}

		//[TestMethod]
		//[TestCategory("Slow")]
		//public async Task Rand_130_Quantum_Double_Limits()
		//{
		//	using var qr = new QuantumRandom(256 * 1024);
		//	double min = 1.0;
		//	double max = 0.0;
		//	for (int i = 0; i < 100000; i++)        // This results in 4 service calls of 256KB
		//	{
		//		bool changed = false;
		//		double d = await qr.NextDouble();
		//		if (d > max)
		//		{
		//			changed = true;
		//			max = d;
		//		}
		//		if (d < min)
		//		{
		//			changed = true;
		//			min = d;
		//		}
		//		if (changed)
		//		{
		//			Trace("{0,8} {1:F20} {2:F20}", i, min, max);
		//		}
		//	}
		//}

		[TestMethod]
		public void Rand_140_Quantum_Stream_Bars()
		{
			using var qs = new QuantumStream();
			byte[] buff = new byte[6 * 1024];
			qs.Read(buff, 0, buff.Length);
			var query = buff.GroupBy(b => b).Select(x => new { Val = x.Key, Count = x.Count() }).OrderBy(x => x.Val).ToArray();
			foreach (var x in query)
			{
				string bar = new string('*', x.Count);
				Trace($"{x.Val,3} {x.Count,4} {bar}");
			}
		}

		[TestMethod]
		public void Rand_141_Quantum_Stream_Read()
		{
			using var qs = new QuantumStream();
			byte[] buff = new byte[1024];
			int count = qs.Read(buff, 0, buff.Length);
			string hex = BitConverter.ToString(buff.Take(64).ToArray()).Replace("-", "");
			Trace($"<{count}>{hex}\u2026");

			buff = new byte[10];
			qs.Read(buff, 3, 4);
			hex = BitConverter.ToString(buff).Replace("-", "");
			Trace($"<{count}>{hex}");
			Assert.AreEqual(0, buff[0]);
			Assert.AreEqual(0, buff[1]);
			Assert.AreEqual(0, buff[2]);
			Assert.AreEqual(0, buff[7]);
			Assert.AreEqual(0, buff[8]);
			Assert.AreEqual(0, buff[9]);
		}

		/// <summary>
		/// Overlapping async read of buffers of bytes from a single random stream.
		/// It's unclear if at the moment this is thread-safe.
		/// </summary>
		[TestMethod]
		public async Task Rand_142_Quantum_Stream_Read_Async()
		{
			async Task<byte[]> GetBuffAsync(QuantumStream qs)
			{
				byte[] buff = new byte[1024];
				_ = await qs.ReadAsync(buff, 0, buff.Length);
				return buff;
			}
			using var qs = new QuantumStream();
			Task<byte[]>[] tasks = Enumerable.Range(0, 10).Select(n => GetBuffAsync(qs)).ToArray();
			await Task.WhenAll(tasks);
			foreach (var task in tasks)
			{
				string hex = BitConverter.ToString(task.Result.Take(64).ToArray()).Replace("-", "");
				Trace($"{hex}\u2026");
			}
		}
	}
}
