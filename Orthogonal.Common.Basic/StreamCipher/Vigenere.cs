using System;

namespace Orthogonal.Common.Basic.StreamCipher
{
	/// <summary>
	/// Implements a stream cipher using the Vigenère algorithm. Also known as a rotating Caesar cipher
	/// or a simple form of a polyalphabetic substitution cipher. This class is for demonstration only,
	/// it does not provide real security (this is often called <i>snake oil</i> or <i>craptography</i>).
	/// </summary>
	[Obsolete("This class is for demonstration only, it does not provide real security.")]
	public class Vigenere : StreamCipher
	{
		int index;

		public Vigenere(byte[] key)
			: base(key)
		{
		}

		public override void TransformCore(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
		{
			for (int i = 0; i < inputCount; i++)
			{
				outputBuffer[i + outputOffset] = (byte)(inputBuffer[i + inputOffset] ^ Key[index++ % Key.Length]);
			}
		}

		public override void Reset()
		{
			index = 0;
		}
	}
}
