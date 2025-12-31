namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// SplitMix uses a simple internal state transition (a Weyl sequence based on adding a constant related
	/// to the golden ratio) combined with a fast, invertible mixing function to produce high-quality output bits.
	/// </summary>
	/// <remarks>
	/// <para>
	/// For more information see <a href="https://dl.acm.org/doi/10.1145/2660193.2660195">Fast splittable pseudorandom number generators</a>.
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum value 0 (0x0) and maximum 2147483646 (0x7FFFFFFE).
	/// Looping to find the Int64 limits reached these values:
	/// <pre>
	///            LOOP |                   MINIMUM |                              MAXIMUM |
	/// 168,320,583,161 | 14154365 0000000000D7FA7D | 9223372036818997015 7FFFFFFFFDDE0F17 |
	/// </pre>
	/// </para>
	/// </remarks>
	public class SplitMix : RandCustomBase
	{
		ulong x;
		ulong y;

		public SplitMix()
		{
			x = NativeNextUlong();
		}

		public SplitMix(long seed)
		{
			x = (ulong)seed;
		}

		public override long NextInt64()
		{
			Step();
			return (long)(y & 0x7fffffffffffffff);
		}

		protected override double SampleCore()
		{
			Step();
			return (y >> 11) * 1.11022302462515654e-16;
		}

		void Step()
		{
			ulong z = (x += 0x9e3779b97f4a7c15);
			z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9;
			z = (z ^ (z >> 27)) * 0x94d049bb133111eb;
			y = z ^ (z >> 31);
		}
	}
}
