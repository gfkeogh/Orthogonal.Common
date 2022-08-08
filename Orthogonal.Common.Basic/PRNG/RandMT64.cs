using System;
using System.Linq;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// 64-bit implementation of the <a href="https://en.wikipedia.org/wiki/Mersenne_Twister" target="_blank">Mersenne Twister</a>
	/// random number generator algorithm by Makoto Matsumoto and Takuji Nishimura.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The output sequence has been verified against the
	/// <a href="http://www.math.sci.hiroshima-u.ac.jp/~m-mat/MT/emt64.html">Mersenne Twister 64bit version</a> reference output.
	/// </para>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) from Core 0.000000000176224 and the 
	/// expected maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999743322.
	/// </para>
	/// <para>
	/// A Core 0.0 is unlikely to be seen because there is a vanishing chance of seeing the limit values of
	/// 0x0000000000000000 and 0xFFFFFFFFFFFFFFFF in a flat random distribution of 64 bit values.
	/// </para>
	/// </remarks>
	public class RandMT64 : RandCustomBase
	{
		const int NN = 312;
		const int MM = 156;
		const ulong MATRIX_A = 0xB5026F5AA96619E9UL;
		const ulong UM = 0xFFFFFFFF80000000UL;
		const ulong LM = 0x7FFFFFFFUL;
		readonly ulong[] mt = new ulong[NN];
		ulong mti = NN + 1;

		/// <summary>
		/// Constructs a 64-bit Mersenne Twister with a random seed;
		/// </summary>
		public RandMT64()
		{
			InitGenRand64(NativeNextUlong());
		}

		/// <summary>
		/// Creates a random number generator seeded with a specified integer.
		/// </summary>
		/// <param name="seed">The seed number for the generator.</param>
		public RandMT64(long seed)
		{
			InitGenRand64((ulong)seed);
		}

		/// <summary>
		/// Creates a random number generator seeded with a specified integer array.
		/// </summary>
		/// <param name="seeds">The seed integer array for the generator.</param>
		public RandMT64(long[] seeds)
		{
			InitByArray64(seeds.Select(s => (ulong)s).ToArray());
		}

		/// <summary>
		/// Initializes mt[NN] with a seed.
		/// </summary>
		void InitGenRand64(ulong seed)
		{
			mt[0] = seed;
			for (mti = 1; mti < NN; mti++)
				mt[mti] = 6364136223846793005UL * (mt[mti - 1] ^ (mt[mti - 1] >> 62)) + mti;
		}

		public override long NextInt64()
		{
			return (long)(RandUint64() & 0x7fffffffffffffff);
		}

		protected override double SampleCore()
		{
			return (RandUint64() >> 11) * 1.11022302462515654e-16;
		}

		/// <summary>
		/// Initialize by an array with array-length.
		/// </summary>
		/// <param name="init_key">init_key is the array for initializing keys</param>
		void InitByArray64(ulong[] init_key)
		{
			int i = 1;
			int j = 0;
			InitGenRand64(19650218UL);
			int k = (NN > init_key.Length ? NN : init_key.Length);
			for (; k > 0; k--)
			{
				mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 62)) * 3935559000370003845UL)) + init_key[j] + (ulong)j; /* non linear */
				i++; j++;
				if (i >= NN)
				{
					mt[0] = mt[NN - 1];
					i = 1;
				}
				if (j >= init_key.Length)
				{
					j = 0;
				}
			}
			for (k = NN - 1; k > 0; k--)
			{
				mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 62)) * 2862933555777941757UL)) - (ulong)i; /* non linear */
				i++;
				if (i >= NN)
				{
					mt[0] = mt[NN - 1]; i = 1;
				}
			}
			mt[0] = 1UL << 63; /* MSB is 1; assuring non-zero initial array */
		}

		/// <summary>
		/// generates a random number on [0, 2^64-1]-interval
		/// </summary>
		ulong RandUint64()
		{
			int i;
			ulong x;
			ulong[] mag01 = { 0UL, MATRIX_A };

			if (mti >= NN)
			{ /* generate NN words at one time */

				/* if init_genrand64() has not been called, */
				/* a default initial seed is used     */
				if (mti == NN + 1)
					InitGenRand64(5489UL);

				for (i = 0; i < NN - MM; i++)
				{
					x = (mt[i] & UM) | (mt[i + 1] & LM);
					mt[i] = mt[i + MM] ^ (x >> 1) ^ mag01[(int)(x & 1UL)];
				}
				for (; i < NN - 1; i++)
				{
					x = (mt[i] & UM) | (mt[i + 1] & LM);
					mt[i] = mt[i + (MM - NN)] ^ (x >> 1) ^ mag01[(int)(x & 1UL)];
				}
				x = (mt[NN - 1] & UM) | (mt[0] & LM);
				mt[NN - 1] = mt[MM - 1] ^ (x >> 1) ^ mag01[(int)(x & 1UL)];

				mti = 0;
			}
			x = mt[mti++];
			x ^= (x >> 29) & 0x5555555555555555UL;
			x ^= (x << 17) & 0x71D67FFFEDA60000UL;
			x ^= (x << 37) & 0xFFF7EEE000000000UL;
			x ^= (x >> 43);
			return x;
		}
	}
}
