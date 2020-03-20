using System;
using System.Linq;
using System.Security.Cryptography;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Implements a stream cipher using the <a href="http://www.vmpcfunction.com/vmpcr.htm">VMPC-R</a> algorithm.
	/// <i>The key schedule code is incomplete. The transformation of standard test vectors by the key schedule
	/// does not match the expected output. The encryption transformation is implemented but not tested yet.</i>
	/// </summary>
	public class VMPCR : StreamCipher
	{
		const int N = 256;
		byte[] S;
		byte[] P;
		readonly byte[] InitKeyRounds = new byte[]
		{
			1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
			2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
			5, 5, 5, 5, 5, 5, 5, 5, 5, 6, 6, 6, 6, 6, 6, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 8, 8, 8, 8, 8, 8, 8, 9, 9, 9, 9, 9, 9, 9,
			10, 10, 10, 10, 10, 10, 11, 11, 11, 11, 11, 11, 12, 12, 12, 12, 12, 12, 13, 13, 13, 13, 13, 13, 14, 14, 14, 14, 14,
			15, 15, 15, 15, 15, 16, 16, 16, 16, 16, 17, 17, 17, 17, 17, 18, 18, 18, 18, 18, 19, 19, 19, 19, 20, 20, 20, 20, 20,
			21, 21, 21, 21, 22, 22, 22, 22, 23, 23, 23, 23, 24, 24, 24, 24, 24, 25, 25, 25, 26, 26, 26, 26, 27, 27, 27, 27,
			28, 28, 28, 28, 29, 29, 29, 29, 30, 30, 30, 31, 31, 31, 31, 32, 32, 32, 33, 33, 33, 33, 34, 34, 34, 35, 35, 35,
			36, 36, 36, 36, 37, 37, 37, 38, 38, 38, 39, 39, 39, 40, 40, 40, 41, 41, 41, 42, 42, 42, 43, 43, 43
		};
		int a, b, c, d, e, f, n;

		public VMPCR(byte[] key, byte[] iv)
			: base(key, iv)
		{
			if (iv == null) { throw new ArgumentNullException("iv"); }
			Reset();
		}

		public override void TransformCore(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
		{
			for (int m = 0; m < inputCount; m++)
			{
				a = P[(a + c + S[n]) % N];
				b = P[(b + a) % N];
				c = P[(c + b) % N];
				d = S[(d + f + P[n]) % N];
				e = S[(e + d) % N];
				f = S[(f + e) % N];
				byte z = S[(S[S[(c + d) % N]] + 1) % N];
				Swap(P, n, f);
				Swap(S, n, a);
				n = ++n % N;
			}
		}

		public override void Reset()	// TODO: Issue #15 - The VMPC-R key schedule does not match the test values.
		{
			S = new byte[N];
			P = new byte[N];
			for (int i = 0; i < N; i++)
			{
				S[i] = P[i] = (byte)i;
			}
			a = b = c = d = e = f = n = 0;
			KSARound(Key);
			KSARound(IV);
			KSARound(Key);
			n = S[(S[S[(c + d) % N]] + 1) % N];
			byte[] temp = new byte[N];
			TransformCore(temp, 0, temp.Length, temp, 0);
		}

		void KSARound(byte[] M)
		{
			int i = 0;
			for (int r = 1; r <= InitKeyRounds[M.Length - 1]; r++)
			{
				for (int x = 0; x < N; x++)
				{
					a = (P[(a + f + M[i]) % N] + i) % N; i = ++i % M.Length;
					b = (P[(b + a + M[i]) % N] + i) % N; i = ++i % M.Length;
					c = (P[(c + b + M[i]) % N] + i) % N; i = ++i % M.Length;
					d = (P[(d + c + M[i]) % N] + i) % N; i = ++i % M.Length;
					e = (P[(e + d + M[i]) % N] + i) % N; i = ++i % M.Length;
					f = (P[(f + e + M[i]) % N] + i) % N; i = ++i % M.Length;
					Swap(P, x, b);
					Swap(S, x, e);
					Swap(P, d, f);
					Swap(S, a, c);
				}
			}
		}

		public void Dump()
		{
			Console.WriteLine("K = " + string.Join(" ", Key.Select(k => $"{k,3}")));
			Console.WriteLine("V = " + string.Join(" ", IV.Select(v => $"{v,3}")));
			Console.WriteLine("P = " + string.Join(" ", P.Select(p => $"{p,3}")));
			Console.WriteLine("S = " + string.Join(" ", S.Select(s => $"{s,3}")));
			Console.WriteLine($"a = {a,3}");
			Console.WriteLine($"b = {b,3}");
			Console.WriteLine($"c = {c,3}");
			Console.WriteLine($"d = {d,3}");
			Console.WriteLine($"e = {e,3}");
			Console.WriteLine($"f = {f,3}");
			Console.WriteLine($"n = {n,3}");
		}
	}
}
