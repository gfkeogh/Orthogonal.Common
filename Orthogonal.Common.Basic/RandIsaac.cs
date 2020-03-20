using System;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// The ISAAC algorithm by Bob Jenkins implemented in a C# class with public methods that are similar
	/// to those in the standard <see cref="Random"/> class. For the author's description see:
	/// <a href="http://burtleburtle.net/bob/rand/isaacafa.html">ISAAC: a fast cryptographic random number generator</a>.
	/// The algorithm also has a <a href="https://en.wikipedia.org/wiki/ISAAC_(cipher)">Wikipedia article</a>.
	/// </summary>
	public class RandIsaac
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
		int rslindex;                           /* count through the results in rsl[] */
		int a;                                                      /* accumulator */
		int b;                                                  /* the last result */
		int c;                      /* counter, guarantees cycle is at least 2^^40 */


		/// <summary>
		/// Constructs an ISAAC RNG with the default seed value of an array of 256 Int32 zeroes.
		/// </summary>
		public RandIsaac()
		{
			mem = new int[SIZE];
			rsl = new int[SIZE];
			Init(false);
		}

		/// <summary>
		/// Constructs an ISAAC RNG seeded by an Int32 array of maximum length <see cref="SIZE"/> (256).
		/// </summary>
		/// <param name="seed">An array of seed Int32 values.</param>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="seed"/> is null.</exception>
		/// <exception cref="ArgumentException">Thrown if <paramref name="seed"/> array length exceeds 256.</exception>
		public RandIsaac(int[] seed)
		{
			if (seed == null) throw new ArgumentNullException(nameof(seed));
			if (seed.Length > SIZE) throw new ArgumentException($"Array length exceeds {SIZE}", nameof(seed));
			mem = new int[SIZE];
			rsl = new int[SIZE];
			for (int i = 0; i < seed.Length; ++i)
			{
				rsl[i] = seed[i];
			}
			Init(true);
		}

		/// <summary>
		/// Retrieves the next Int32 pseudo-random value.
		/// </summary>
		/// <returns>A 32-bit signed random number in the range <see cref="int.MinValue"/> to <see cref="int.MaxValue"/> inclusive.</returns>
		public int Next()
		{
			if (0 == rslindex--)
			{
				FillBuffer();
				rslindex = SIZE - 1;
			}
			return rsl[rslindex];
		}

		/// <summary>
		/// Retrieves the next double precision pseudo-random value.
		/// </summary>
		/// <returns>An 8-byte double-precision floating point number in the range 0 to 1 inclusive.</returns>
		public double NextDouble()
		{
			return (double)(UInt32)Next() / uint.MaxValue;
		}

		/// <summary>
		/// Retrieves an array of pseudo-random bytes.
		/// </summary>
		/// <param name="count">The count of bytes to retrieve. The count must be &gt;= zero.</param>
		/// <returns>An array of random bytes.</returns>
		public byte[] NextBytes(int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("Buffer count is negative");
			if (count == 0) return new byte[0];
			int full = Math.DivRem(count, 4, out int rem);
			byte[] buffer = new byte[count];
			for (int i = 0; i < full; i++)
			{
				byte[] ibuff = BitConverter.GetBytes(Next());
				Array.Copy(ibuff, 0, buffer, i * 4, 4);
			}
			if (rem > 0)
			{
				byte[] ibuff = BitConverter.GetBytes(Next());
				Array.Copy(ibuff, 0, buffer, full * 4, rem);
			}
			return buffer;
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
