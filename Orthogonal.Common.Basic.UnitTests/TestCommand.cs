using System;
using Orthogonal.Common.Basic.PRNG;

namespace Orthogonal.Common.Basic.UnitTests;

internal class TestCommand
{
	[STAThread]
	static void Main(string[] args)
	{
		XoshiroLimits64();
	}

	static void XoshiroLimits32()
	{
		var rand = new RandXoshiro256StarStar();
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
			}
		}
	}

	static void XoshiroLimits64()
	{
		var rand = new RandXoshiro256StarStar();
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
				Console.WriteLine($"{i,16:N0} | {min,20} {min:X16} | {max,20} {max:X16}");
			}
		}
	}
}
