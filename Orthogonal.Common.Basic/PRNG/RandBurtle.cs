using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// Bob Burtle's small and fast noncryptographic PRNG (circa 2009). See <a href="http://www.burtleburtle.net/bob/rand/smallprng.html" target="_blank">burtleburtle.net</a>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) from Core 0.0 and the 
	/// maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999767169.
	/// </para>
	/// </remarks>
	public sealed class RandBurtle : RandCustomBase
	{
		uint a, b, c, d;

		public RandBurtle() : this(Guid.NewGuid().GetHashCode())
		{
		}

		public RandBurtle(int seed)
		{
			a = 0xf1ea5eed;
			b = c = d = (uint)seed;
			for (int i = 0; i < 20; i++)
			{
				NextUint();
			}
		}

		static uint Rot(uint x, int k) => ((x << k) | (x >> (32 - k)));

		uint NextUint()
		{
			uint e = a - Rot(b, 27);
			a = b ^ Rot(c, 17);
			b = c + d;
			c = d + e;
			d = e + a;
			return d;
		}

		protected override double SampleCore()
		{
			double d = 1.0;
			while (d == 1.0)
			{
				d = NextUint() / (double)uint.MaxValue;
			}
			return d;
		}
	}
}
