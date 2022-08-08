using System.Diagnostics;
using System.Security.Cryptography;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using Orthogonal.Common.Basic.PRNG;

namespace Orthogonal.Common.Basic.UnitTests48
{
	[TestClass]
	public class RandSpeedTests : FixtureBase
	{
		[TestMethod]
		[TestCategory("Slow")]
		public void T010_Speed()
		{
			var results = RandAll.Select(r => new { r.GetType().Name, Count= RunCount(r) });
			var lines = results.OrderByDescending(x => x.Count).Select(x => new { x.Name, Count = $"{x.Count:N0}" }).Tablize();
			foreach (string line in lines) Trace(line);
			string file = Path.Combine(Path.GetTempPath(), "_rand_speed.csv");
			using (var writer = new StreamWriter(file))
			{
				foreach (var result in results.OrderByDescending(x => x.Count))
				{
					writer.WriteLine($"{result.Name},{result.Count}");
				}
			}
			Process.Start(new ProcessStartInfo() { UseShellExecute = true, FileName = file });
		}

		int RunCount(IRandom rand)
		{
			Console.WriteLine($"Run {rand.GetType().Name}");
			//double min = double.MaxValue;
			//double max = double.MinValue;
			int loops = 8_000_000;
			var watch = new Stopwatch();
			watch.Start();
			for (int i = 0; i < loops; i++)
			{
				double d = rand.NextDouble();
				//if (d < min) min = d;
				//if (d > max) max = d;
			}
			double persec = loops / watch.Elapsed.TotalSeconds;
			//Console.WriteLine($" Min = {min} Max = {max}");
			watch.Stop();
			return (int)persec;
		}

		IRandom[] RandAll => new IRandom[]
		{
			new RandEcuyer88(),
			new RandEcuyer88S(),
			new RandEcuyerLFSR113(),
			new RandEcuyerLFSR258(),
			new RandEcuyerMRG63k3a(),
			new RandIsaac(),
			new RandMT(),
			new RandMT64(),
			new RandXoroshiro128PlusPlus(),
			new RandXoroshiro256PlusPlus(),
			new CryptoRNG(),
			new QuickDirty32(),
			new QuickDirty64to32(),
			new NetRandom()
		};
	}

	/*
	Speed tests in July 2022 produced the following results. The fact that the standard
	.NET Random class wins is incredibly surprising. It even beats the quick-n-dirty 32-bit,
	which is so astounding that I suspect there is some unknown effect skewing the results.
	This is still being investigated.
    ┌──────────────────────────┬────────┐
    │ Name                     │ m/sec  │
	├──────────────────────────┼────────┤
    │ NetRandom                │  86.5  │
    │ QuickDirty32             │  80.1  │
    │ QuickDirty64to32         │  49.3  │
    │ RandEcuyerLFSR113        │  34.0  │
    │ RandEcuyer88             │  33.4  │
    │ RandEcuyerLFSR258        │  27.7  │
    │ RandMT                   │  26.2  │
    │ RandIsaac                │  25.0  │
    │ RandEcuyer88S            │  23.0  │
    │ RandXoroshiro256PlusPlus │  21.3  │
    │ RandXoroshiro128PlusPlus │  21.2  │
    │ RandMT64                 │  20.4  │
    │ RandEcuyerMRG63k3a       │   7.9  │
    │ CryptoRNG                │   2.4  │
    └──────────────────────────┴────────┘
	*/

	public sealed class CryptoRNG : IRandom, IDisposable
	{
		readonly RandomNumberGenerator rng;
		readonly byte[] buff = new byte[8];

		public CryptoRNG() => rng = RandomNumberGenerator.Create();

		public void Dispose() => rng?.Dispose();
		public int Next() => throw new System.NotImplementedException();
		public int Next(int maxValue) => throw new System.NotImplementedException();
		public int Next(int minValue, int maxValue) => throw new System.NotImplementedException();
		public void NextBytes(byte[] bytes) => throw new System.NotImplementedException();
		public long NextInt64() => throw new System.NotImplementedException();

		public double NextDouble()
		{
			rng.GetBytes(buff, 0, buff.Length);
			ulong u = BitConverter.ToUInt64(buff, 0);
			return (u >> 11) * 1.11022302462515654e-16;
		}
	}

	public sealed class QuickDirty32 : IRandom
	{
		uint u;

		public QuickDirty32() => u = (uint)Guid.NewGuid().GetHashCode();

		public int Next() => throw new System.NotImplementedException();
		public int Next(int maxValue) => throw new System.NotImplementedException();
		public int Next(int minValue, int maxValue) => throw new System.NotImplementedException();
		public void NextBytes(byte[] bytes) => throw new System.NotImplementedException();
		public long NextInt64() => throw new System.NotImplementedException();

		public double NextDouble()
		{
			u = 1664525u * u + 1013904223u;
			return u / (double)uint.MaxValue;
		}
	}

	public sealed class QuickDirty64to32 : IRandom
	{
		ulong u;

		public QuickDirty64to32() => u = (uint)Guid.NewGuid().GetHashCode();

		public int Next() => throw new System.NotImplementedException();
		public int Next(int maxValue) => throw new System.NotImplementedException();
		public int Next(int minValue, int maxValue) => throw new System.NotImplementedException();
		public void NextBytes(byte[] bytes) => throw new System.NotImplementedException();
		public long NextInt64() => throw new System.NotImplementedException();

		public double NextDouble()
		{
			u = u * 2770643476577ul + 4354685564936844689ul;
			uint i = (uint)(u >> 32) ^ (uint)u;
			return u / (double)uint.MaxValue;
		}
	}

	public sealed class NetRandom : IRandom
	{
		readonly Random rand;

		public NetRandom() => rand = new Random(Guid.NewGuid().GetHashCode());

		public int Next() => throw new System.NotImplementedException();
		public int Next(int maxValue) => throw new System.NotImplementedException();
		public int Next(int minValue, int maxValue) => throw new System.NotImplementedException();
		public void NextBytes(byte[] bytes) => throw new System.NotImplementedException();
		public long NextInt64() => throw new System.NotImplementedException();

		public double NextDouble()
		{
			return rand.NextDouble();
		}
	}
}
