using System;
using System.Linq;

namespace Orthogonal.Common.Basic.StreamCipher
{
	/// <summary>
	/// Implements a stream cipher using the <a href="http://en.wikipedia.org/wiki/RC4#Spritz">Spritz</a> algorithm.
	/// </summary>
	public class Spritz : StreamCipher
	{
		const int N = 256;
		byte[] sbox;
		int i, j, k;
		byte z;
		const int W = 43;

		public Spritz(byte[] key)
			: base(key)
		{
			Reset();
		}

		public override void TransformCore(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
		{
			for (int m = 0; m < inputCount; m++)
			{
				i = (i + W) % N;
				j = (k + sbox[(j + sbox[i]) % N]) % N;
				k = (k + i + sbox[j]) % N;
				Swap(sbox, i, j);
				z = sbox[(j + sbox[(i + sbox[(z + k) % N]) % N]) % N];
				outputBuffer[m + outputOffset] = (byte)(inputBuffer[m + inputOffset] ^ z);
			}
		}

		public override void Reset()
		{
			sbox = Enumerable.Range(0, N).Select(n => (byte)n).ToArray();
			for (j = 0, i = 0; i < N; i++)
			{
				j = (j + sbox[i] + Key[i % Key.Length]) % N;
				Swap(sbox, i, j);
			}
			i = j = k = 0;
			z = 0;
		}
	}
}
