using System;
using System.Linq;

namespace Orthogonal.Common.Basic.StreamCipher
{
	/// <summary>
	/// Implements a stream cipher using the <a href="http://en.wikipedia.org/wiki/RC4">RC4</a> algorithm.
	/// </summary>
	[Obsolete("This legacy stream cipher should replaced with a more modern and effective one")]
	public class RC4 : StreamCipher
	{
		const int N = 256;
		byte[] S;
		int i, j;

		public RC4(byte[] key)
			: base(key)
		{
			Reset();
		}

		public override void TransformCore(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
		{
			for (int m = 0; m < inputCount; m++)
			{
				i = ++i % N;
				j = (j + S[i]) % N;
				Swap(S, i, j);
				int x = (S[i] + S[j]) % N;
				byte z = (byte)(S[x] % N);
				outputBuffer[m + outputOffset] = (byte)(inputBuffer[m + inputOffset] ^ z);
			}
		}

		public override void Reset()
		{
			S = Enumerable.Range(0, N).Select(n => (byte)n).ToArray();
			j = 0;
			for (i = 0; i < N; i++)
			{
				j = (j + S[i%N] + Key[i % Key.Length]) % N;
				Swap(S, i, j);
			}
			i = j = 0;
		}
	}
}
