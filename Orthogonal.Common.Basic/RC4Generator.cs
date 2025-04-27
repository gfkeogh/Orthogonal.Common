using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// An experimental utility class based upon the RC4 algorithm.
	/// See: <a href="https://en.wikipedia.org/wiki/RC4" target="_blank">RC4 on Wikipedia</a>.
	/// </summary>
	[Obsolete("The class contains an algorithm that is obsolete and not suitable for cryptography. This class only exists for experiments.")]
	public static class RC4Utility
	{
		const int M = 0x000000ff;
		const int N = 256;

		/// <summary>
		/// Generates an RC4 byte keystream that is intended to be XOR'd with plaintext.
		/// </summary>
		/// <param name="key">A non-empty string to generate the encryption key bytes via UTF-8 encoding.</param>
		/// <returns>An enumerable endless byte keystream.</returns>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="key"/> is null.</exception>
		/// <exception cref="ArgumentException">Thrown if the <paramref name="key"/> is an empty string.</exception>
		public static IEnumerable<byte> Keystream(string key)
		{
			if (key == null) throw new ArgumentNullException(nameof(key));
			if (key.Length == 0) throw new ArgumentException($"Empty string key", nameof(key));
			return Keystream(Encoding.UTF8.GetBytes(key));
		}

		/// <summary>
		/// Generates an RC4 byte keystream that is intended to be XOR'd with plaintext.
		/// </summary>
		/// <param name="key">A non-zero length encryption key byte array.</param>
		/// <returns>An enumerable endless byte keystream.</returns>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="key"/> is null.</exception>
		/// <exception cref="ArgumentException">Thrown if the <paramref name="key"/> is zero-length.</exception>
		public static IEnumerable<byte> Keystream(byte[] key)
		{
			if (key == null) throw new ArgumentNullException(nameof(key));
			if (key.Length == 0) throw new ArgumentException($"Zero length byte array key", nameof(key));
			var S = Enumerable.Range(0, N).Select(n => (byte)n).ToArray();
			int i = 0;
			int j = 0;
			for (i = 0; i < N; i++)
			{
				int ki = i % key.Length;
				j = (j + S[i] + key[ki]) & M;
				(S[i], S[j]) = (S[j], S[i]);
			}
			j = 0;
			i = 0;
			while (true)
			{
				i = ++i & M;
				j = (j + S[i]) & M;
				(S[i], S[j]) = (S[j], S[i]);
				int t = (S[i] + S[j]) & M;
				yield return S[t];
			}
		}
	}
}
