using System;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Managed code implementation of the Mersenne Twister random number generator algorithm by
	/// Makoto Matsumoto and Takuji Nishimura.
	/// </summary>
	[CLSCompliant(false)]
	public class RandMT
	{
		const int N = 624;
		const int M = 397;
		const uint MATRIX_A = 0x9908b0dfU;		/* constant vector a */
		const uint UPPER_MASK = 0x80000000U;	/* most significant w-r bits */
		const uint LOWER_MASK = 0x7fffffffU;	/* least significant r bits */
		static readonly uint[] mt = new uint[N];			/* the array for the state vector  */
		static uint mti = N + 1;				/* mti==N+1 means mt[N] is not initialized */
		static readonly uint[] mag01 = { 0x0U, MATRIX_A };

		/// <summary>
		/// Creates a random number generator seeded with the current time milliseconds.
		/// </summary>
		public RandMT()
		{
			InitGenrand((uint)DateTime.Now.Millisecond);
		}

		/// <summary>
		/// Creates a random number generator seeded with a specified integer.
		/// </summary>
		/// <param name="seed">The seed number for the generator.</param>
		public RandMT(uint seed)
		{
			InitGenrand(seed);
		}

		/// <summary>
		/// Creates a rand number generator seeded with a specified integer array.
		/// </summary>
		/// <param name="seeds">The seed integer array for the generator.</param>
		public RandMT(uint[] seeds)
		{
			InitByArray(seeds);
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
				mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 30)) * 1664525U)) + init_key[j] + j;	/* non linear */
				mt[i] &= 0xffffffffU;		/* for WORDSIZE > 32 machines */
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
				mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 30)) * 1566083941U)) - i;		/* non linear */
				mt[i] &= 0xffffffffU;		/* for WORDSIZE > 32 machines */
				i++;
				if (i >= N)
				{
					mt[0] = mt[N - 1];
					i = 1;
				}
			}
			mt[0] = 0x80000000U;		/* MSB is 1; assuring non-zero initial array */
		}

		#endregion

		#region Standard Random Mockups

		/// <summary>
		/// Generates a random positive signed integer in the interval [0,0x7fffffff]. The value
		/// is created by simply dropping the high-order sign bit of the raw unsigned value.
		/// </summary>
		/// <returns>A random positive signed integer in the interval [0,0x7fffffff].</returns>
		public int Next()
		{

			return RandInt31();
		}

		/// <summary>
		/// Generates a random positive integer in the interval [0,maxValue). The value will be
		/// GE zero and LT maxValue.
		/// </summary>
		/// <param name="maxValue">The maximum value ceiling.</param>
		/// <returns>A random positive integer in the interval [0,maxValue).</returns>
		public int Next(int maxValue)
		{
			return Next(0, maxValue);
		}

		/// <summary>
		/// Generates a random positive integer in the interval [minValue,maxValue). The value will
		/// be GE minValue and LT maxValue.
		/// </summary>
		/// <param name="minValue">The minimum value floor.</param>
		/// <param name="maxValue">The maximum value ceiling.</param>
		/// <returns>A random positive integer in the interval [minValue,maxValue).</returns>
		/// <exception cref="ArgumentException">Thrown if the range is invalid.</exception>
		public int Next(int minValue, int maxValue)
		{
			if (minValue >= maxValue)
				throw new ArgumentException($"Next({minValue},{maxValue}) sequence error");
			double d = (maxValue - minValue) * RandDouble2() + minValue;
			return (int)d;
		}

		/// <summary>
		/// Generates a random real number in the range [0,1). The value will be GE zero and LT 1.0.
		/// </summary>
		/// <returns>A random real number in the range [0,1).</returns>
		public double NextDouble()
		{
			return RandDouble2();
		}

		#endregion

		#region Original C Functions

		/// <summary>
		/// Generates a random unsigned integer in the interval [0,0xffffffff].
		/// </summary>
		/// <remarks>This is the core method that is used to generate other random numbers in
		/// different normalized ranges.</remarks>
		/// <returns>A random unsigned integer in the range [0,0xffffffff].</returns>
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

		/// <summary>
		/// Generates a random signed integer in the range [0,0x7fffffff].
		/// </summary>
		public int RandInt31()
		{
			return (int)(RandUint32() >> 1);
		}

		/// <summary>
		/// Generates a random double in the real interval [0,1].
		/// </summary>
		public double RandDouble1()
		{
			return RandUint32() * (1.0 / 4294967295.0); /* divided by 2^32-1 */
		}

		/// <summary>
		/// Generates a random double in the real interval [0,1).
		/// </summary>
		public double RandDouble2()
		{
			return RandUint32() * (1.0 / 4294967296.0); /* divided by 2^32 */
		}

		/// <summary>
		/// Generates a random double in the real interval (0,1).
		/// </summary>
		public double RandDouble3()
		{
			return (((double)RandUint32()) + 0.5) * (1.0 / 4294967296.0); /* divided by 2^32 */

		}

		/// <summary>
		/// Generates a random number in the real interval [0,1) with 53-bit resolution.
		/// </summary>
		public double RandDouble53()
		{
			uint a = RandUint32() >> 5, b = RandUint32() >> 6;
			return (a * 67108864.0 + b) * (1.0 / 9007199254740992.0);
		}

		#endregion
	}
}
