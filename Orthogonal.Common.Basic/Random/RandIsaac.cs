using System;
using System.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// The ISAAC algorithm by Bob Jenkins implemented in a C# class with public methods that are similar
	/// to those in the standard <see cref="Random"/> class. For the author's description see:
	/// <a href="http://burtleburtle.net/bob/rand/isaacafa.html">ISAAC: a fast cryptographic random number generator</a>.
	/// The algorithm also has a <a href="https://en.wikipedia.org/wiki/ISAAC_(cipher)">Wikipedia article</a>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Long running tests have observed the expected minimum values Next 0 (0x0) and Core 0.0 and the 
	/// expected maximum Next 2147483646 (0x7FFFFFFE) from Core 0.999999999534339.
	/// </para>
	/// </remarks>
	public class RandIsaac : RandCustomBase
	{
		const int SIZEL = 8;                     /* log of size of rsl[] and mem[] */
		/// <summary>
		/// Gets the length (size) of the internal Int32 array buffers that seed the generator and maintains its
		/// internal state. The algorithm's value is currently defined to be 256.
		/// </summary>
		public const int SIZE = 1 << SIZEL;             /* size of rsl[] and mem[] */
		const int MASK = (SIZE - 1) << 2;               /* for pseudorandom lookup */
		readonly int[] rsl;                       /* the results given to the user */
		readonly int[] mem;                                  /* the internal state */
		int rslindex;                        /* count through the results in rsl[] */
		int a;                                                      /* accumulator */
		int b;                                                  /* the last result */
		int c;                      /* counter, guarantees cycle is at least 2^^40 */


		/// <summary>
		/// Constructs an ISAAC RNG with the default seed value of an array of 256 Int32 zeroes.
		/// </summary>
		public RandIsaac()
		{
			mem = Enumerable.Range(0, SIZE).Select(i => Guid.NewGuid().GetHashCode()).ToArray();
			rsl = Enumerable.Range(0, SIZE).Select(i => Guid.NewGuid().GetHashCode()).ToArray();
			Init(true);
		}

		/// <summary>
		/// Constructs an ISAAC RNG seeded by an Int32 array of maximum length <see cref="SIZE"/> (256).
		/// </summary>
		/// <param name="seed">An optional array of seed Int32 values, when null or zero-length it is the same
		/// as using the empty constructor.</param>
		public RandIsaac(int[] seed)
		{
			mem = new int[SIZE];
			rsl = new int[SIZE];
			if (seed?.Length > 0)
			{
				for (int i = 0; i < seed.Length; ++i)
				{
					rsl[i % SIZE] ^= seed[i];
				}
			}
			Init(true);
		}

		public override long NextInt64()
		{
			uint u1 = (uint)IsaacNextInt32() ^ 0x7fffffff;
			uint u2 = (uint)IsaacNextInt32();
			return ((long)u1 << 32) + u2;
		}

		/// <summary>
		/// Retrieves the next signed Int32 state value.
		/// </summary>
		/// <returns>A 32-bit signed random number in the range <see cref="int.MinValue"/> to <see cref="int.MaxValue"/> inclusive.</returns>
		int IsaacNextInt32()
		{
			if (0 == rslindex--)
			{
				FillBuffer();
				rslindex = SIZE - 1;
			}
			return rsl[rslindex];
		}

		protected override double SampleCore()
		{
			double d = 1.0;
			while (d == 1.0)
			{
				int i = IsaacNextInt32();
				uint u = (uint)i;
				d = u / (double)uint.MaxValue;
			}
			// A LINQPad script shows the following results from different i.
			// Luckily we get a correct Next range from 0 to 7FFFFFFE.
			//--------------------------------
			//  i  d                  Next
			//--------------------------------
			//  3  0.000000000698492  00000001
			//  2  0.000000000465661  00000000
			//  1  0.000000000232831  00000000
			//  0  0.000000000000000  00000000
			// -1  1.000000000000000  00000000 (rejected)
			// -2  0.999999999767169  7FFFFFFE
			// -3  0.999999999534339  7FFFFFFE
			// -4  0.999999999301508  7FFFFFFD
			//--------------------------------
			return d;
		}

		/* Generate 256 results. This is a fast (not small) implementation. */
		void FillBuffer()
		{
			int i, j, x, y;

			b += ++c;
			for (i = 0, j = SIZE / 2; i < SIZE / 2;)
			{
				x = mem[i];
				a ^= a << 13;
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;

				x = mem[i];
				a ^= (int)((uint)a >> 6);
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;

				x = mem[i];
				a ^= a << 2;
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;

				x = mem[i];
				a ^= (int)((uint)a >> 16);
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;
			}

			for (j = 0; j < SIZE / 2;)
			{
				x = mem[i];
				a ^= a << 13;
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;

				x = mem[i];
				a ^= (int)((uint)a >> 6);
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;

				x = mem[i];
				a ^= a << 2;
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;

				x = mem[i];
				a ^= (int)((uint)a >> 16);
				a += mem[j++];
				mem[i] = y = mem[(x & MASK) >> 2] + a + b;
				rsl[i++] = b = mem[((y >> SIZEL) & MASK) >> 2] + x;
			}
		}

		//* initialize, or reinitialize, this instance of rand */
		void Init(bool flag)
		{
			int i;
			int a, b, c, d, e, f, g, h;
			a = b = c = d = e = f = g = h = unchecked((int)0x9e3779b9);                        /* the golden ratio */

			for (i = 0; i < 4; ++i)
			{
				a ^= b << 11; d += a; b += c;
				b ^= (int)((uint)c >> 2); e += b; c += d;
				c ^= d << 8; f += c; d += e;
				d ^= (int)((uint)e >> 16); g += d; e += f;
				e ^= f << 10; h += e; f += g;
				f ^= (int)((uint)g >> 4); a += f; g += h;
				g ^= h << 8; b += g; h += a;
				h ^= (int)((uint)a >> 9); c += h; a += b;
			}

			for (i = 0; i < SIZE; i += 8)
			{              /* fill in mem[] with messy stuff */
				if (flag)
				{
					a += rsl[i]; b += rsl[i + 1]; c += rsl[i + 2]; d += rsl[i + 3];
					e += rsl[i + 4]; f += rsl[i + 5]; g += rsl[i + 6]; h += rsl[i + 7];
				}
				a ^= b << 11; d += a; b += c;
				b ^= (int)((uint)c >> 2); e += b; c += d;
				c ^= d << 8; f += c; d += e;
				d ^= (int)((uint)e >> 16); g += d; e += f;
				e ^= f << 10; h += e; f += g;
				f ^= (int)((uint)g >> 4); a += f; g += h;
				g ^= h << 8; b += g; h += a;
				h ^= (int)((uint)a >> 9); c += h; a += b;
				mem[i] = a; mem[i + 1] = b; mem[i + 2] = c; mem[i + 3] = d;
				mem[i + 4] = e; mem[i + 5] = f; mem[i + 6] = g; mem[i + 7] = h;
			}

			if (flag)
			{           /* second pass makes all of seed affect all of mem */
				for (i = 0; i < SIZE; i += 8)
				{
					a += mem[i]; b += mem[i + 1]; c += mem[i + 2]; d += mem[i + 3];
					e += mem[i + 4]; f += mem[i + 5]; g += mem[i + 6]; h += mem[i + 7];
					a ^= b << 11; d += a; b += c;
					b ^= (int)((uint)c >> 2); e += b; c += d;
					c ^= d << 8; f += c; d += e;
					d ^= (int)((uint)e >> 16); g += d; e += f;
					e ^= f << 10; h += e; f += g;
					f ^= (int)((uint)g >> 4); a += f; g += h;
					g ^= h << 8; b += g; h += a;
					h ^= (int)((uint)a >> 9); c += h; a += b;
					mem[i] = a; mem[i + 1] = b; mem[i + 2] = c; mem[i + 3] = d;
					mem[i + 4] = e; mem[i + 5] = f; mem[i + 6] = g; mem[i + 7] = h;
				}
			}

			FillBuffer();
			rslindex = SIZE;
		}
	}
}
