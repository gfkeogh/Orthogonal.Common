using System;
using System.Linq;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// 32-bit implementation of the <a href="https://en.wikipedia.org/wiki/Mersenne_Twister" target="_blank">Mersenne Twister</a>
	/// random number generator algorithm by Makoto Matsumoto and Takuji Nishimura.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) and Core 0.0 and the 
	/// expected maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999790607.
	/// </para>
	/// </remarks>
	public class RandMT : RandCustomBase
	{
		const int N = 624;
		const int M = 397;
		const uint MATRIX_A = 0x9908b0dfU;                 /* constant vector a */
		const uint UPPER_MASK = 0x80000000U;               /* most significant w-r bits */
		const uint LOWER_MASK = 0x7fffffffU;               /* least significant r bits */
		static readonly uint[] mt = new uint[N];           /* the array for the state vector  */
		static uint mti = N + 1;                           /* mti==N+1 means mt[N] is not initialized */
		static readonly uint[] mag01 = { 0x0U, MATRIX_A };

		/// <summary>
		/// Creates a random number generator with a random seed.
		/// </summary>
		public RandMT()
		{
			InitGenrand((uint)NativeNextInt(0, int.MaxValue));
		}

		/// <summary>
		/// Creates a random number generator seeded with a specified integer.
		/// </summary>
		/// <param name="seed">The seed number for the generator.</param>
		public RandMT(int seed)
		{
			InitGenrand((uint)seed);
		}

		/// <summary>
		/// Creates a random number generator seeded with a specified integer array.
		/// </summary>
		/// <param name="seeds">The seed integer array for the generator.</param>
		public RandMT(int[] seeds)
		{
			InitByArray(seeds.Select(i => (uint)i).ToArray());
		}

		public override long NextInt64()
		{
			uint u1 = RandUint32() ^ 0x7fffffff;
			uint u2 = RandUint32();
			return ((long)u1 << 32) + u2;
		}

		protected override double SampleCore()
		{
			double d = 1.0;
			while (d == 1.0)
			{
				uint u = RandUint32();
				d = u / (double)uint.MaxValue;
			}
			return d;
		}

		/// <summary>
		/// <i>This method was in the original C code. It is probably a cryptic way of combining two 32-bit numbers
		/// into a 64-bit number which then has 53 bits converted into a floating-point number so that all possible
		/// values can be produced. A shift-and-multiply is an easier way to do that. This method remains in the
		/// class as a reference.</i>
		/// </summary>
		public double NextDouble53()
		{
			uint u1 = RandUint32();
			uint u2 = RandUint32();
			uint a = u1 >> 5;
			uint b = u2 >> 6;
			//         67108864 = 0x400_0000
			// 9007199254740992 = 0x20_0000_0000_0000
			return (a * 67108864.0 + b) * (1.0 / 9007199254740992.0);
		}

		#region Initializers

		/// <summary>
		/// initializes mt[N] with a seed
		/// </summary>
		/// <param name="s"></param>
		void InitGenrand(uint s)
		{
			mt[0] = s & 0xffffffffU;
			for (mti = 1; mti < N; mti++)
			{
				mt[mti] = (1812433253U * (mt[mti - 1] ^ (mt[mti - 1] >> 30)) + mti);
				/* See Knuth TAOCP Vol2. 3rd Ed. P.106 for multiplier. */
				/* In the previous versions, MSBs of the seed affect   */
				/* only MSBs of the array mt[].                        */
				/* 2002/01/09 modified by Makoto Matsumoto             */
				mt[mti] &= 0xffffffffU;
				/* for >32 bit machines */
			}
		}

		/// <summary>
		/// initialize by an array with array-length
		/// init_key is the array for initializing keys
		/// key_length is its length
		/// slight change for C++, 2004/2/26
		/// </summary>
		void InitByArray(uint[] init_key)
		{
			uint i, j;
			int k;
			InitGenrand(19650218U);
			i = 1; j = 0;
			k = (N > init_key.Length ? N : init_key.Length);
			for (; k != 0; k--)
			{
				mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 30)) * 1664525U)) + init_key[j] + j;   /* non linear */
				mt[i] &= 0xffffffffU;       /* for WORDSIZE > 32 machines */
				i++; j++;
				if (i >= N)
				{
					mt[0] = mt[N - 1];
					i = 1;
				}
				if (j >= init_key.Length)
					j = 0;
			}
			for (k = N - 1; k != 0; k--)
			{
				mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 30)) * 1566083941U)) - i;      /* non linear */
				mt[i] &= 0xffffffffU;       /* for WORDSIZE > 32 machines */
				i++;
				if (i >= N)
				{
					mt[0] = mt[N - 1];
					i = 1;
				}
			}
			mt[0] = 0x80000000U;        /* MSB is 1; assuring non-zero initial array */
		}

		#endregion

		/// <summary>
		/// Generates a random unsigned integer in the interval [0,0xFFFFFFFF].
		/// <i>This methods was a public function in the original C code, so it remains here as a reference.
		/// It is not part of the standard Random class interface.</i>
		/// </summary>
		/// <remarks>This is the core method that is used to generate other random numbers in
		/// different normalized ranges.</remarks>
		/// <returns>A random unsigned integer in the range [0,0xFFFFFFFF].</returns>
		[CLSCompliant(false)]
		public uint RandUint32()
		{
			uint y;

			if (mti >= N)
			{ /* generate N words at one time */
				int kk;
				if (mti == N + 1)   /* if init_genrand() has not been called, */
					InitGenrand(5489U); /* a default initial seed is used */
				for (kk = 0; kk < N - M; kk++)
				{
					y = (mt[kk] & UPPER_MASK) | (mt[kk + 1] & LOWER_MASK);
					mt[kk] = mt[kk + M] ^ (y >> 1) ^ mag01[y & 0x1U];
				}
				for (; kk < N - 1; kk++)
				{
					y = (mt[kk] & UPPER_MASK) | (mt[kk + 1] & LOWER_MASK);
					mt[kk] = mt[kk + (M - N)] ^ (y >> 1) ^ mag01[y & 0x1U];
				}
				y = (mt[N - 1] & UPPER_MASK) | (mt[0] & LOWER_MASK);
				mt[N - 1] = mt[M - 1] ^ (y >> 1) ^ mag01[y & 0x1U];
				mti = 0;
			}
			y = mt[mti++];
			/* Tempering */
			y ^= (y >> 11);
			y ^= (y << 7) & 0x9d2c5680U;
			y ^= (y << 15) & 0xefc60000U;
			y ^= (y >> 18);
			return y;
		}
	}
}
