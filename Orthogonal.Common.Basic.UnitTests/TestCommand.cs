using System;
using Orthogonal.Common.Basic.PRNG;

namespace Orthogonal.Common.Basic.UnitTests;

internal class TestCommand
{
	[STAThread]
	static void Main(string[] args)
	{
		//XoshiroLimits32(new SplitMix());
		XoshiroLimits64(new SplitMix());
		//XoshiroLimits32(new RandXoshiro512PlusPlus());
		//XoshiroLimits64(new RandXoshiro512PlusPlus());
	}

	static void XoshiroLimits32(IRandom rand)
	{
		Console.WriteLine(rand.GetType().FullName);
		int min = int.MaxValue;
		int max = int.MinValue;
		for (long i = 0; ; i++)
		{
			bool changed = false;
			int r = rand.Next();
			if (r < min)
			{
				min = r;
				changed = true;
			}
			if (r > max)
			{
				max = r;
				changed = true;
			}
			if (changed)
			{
				Console.WriteLine($"{i,16:N0} | {min,10} {min:X8} | {max,10} {max:X8}");
				if (min == 0 && max == int.MaxValue - 1) break;
			}
		}
	}

	static void XoshiroLimits64(IRandom rand)
	{
		Console.WriteLine(rand.GetType().FullName);
		long min = long.MaxValue;
		long max = long.MinValue;
		for (long i = 0; ; i++)
		{
			bool changed = false;
			long r = rand.NextInt64();
			if (r < min)
			{
				min = r;
				changed = true;
			}
			if (r > max)
			{
				max = r;
				changed = true;
			}
			if (changed)
			{
				Console.WriteLine($"{i,16:N0} | {min,19} {min:X16} | {max,19} {max:X16}");
				if (min == 0 && max == long.MaxValue - 1) break;
			}
		}
	}
}
