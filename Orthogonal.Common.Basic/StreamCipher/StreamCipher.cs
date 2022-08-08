using System;
using System.IO;
using System.Linq;

namespace Orthogonal.Common.Basic.StreamCipher
{
	/// <summary>
	/// An abstract base class for stream cipher implementations.
	/// </summary>
	public abstract class StreamCipher : IStreamCipher
	{
		/// <summary>
		/// Constructs the base class of a steam cipher.
		/// </summary>
		/// <param name="key">A non-empty byte array containing the key to be associated
		/// with the instance of the stream cipher.</param>
		/// <param name="iv">An optional initialisation vector for the cipher.</param>
		public StreamCipher(byte[] key, byte[] iv)
		{
			if (key == null) { throw new ArgumentNullException("key"); }
			if (key.Length == 0) { throw new ArgumentException("key length is zero"); }
			this.Key = key;
			this.IV = iv; 
		}

		public StreamCipher(byte[] key)
			: this(key, null)
		{
		}

		public byte[] Key { get; private set; }

		public byte[] IV { get; private set; }

		public abstract void TransformCore(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset);

		public abstract void Reset();

		public void Transform(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
		{
			TransformCore(inputBuffer, inputOffset, inputCount, outputBuffer, outputOffset);
		}

		public byte[] Transform(byte[] inputBuffer, int inputOffset, int inputCount)
		{
			byte[] outputBuffer = new byte[inputCount];
			TransformCore(inputBuffer, inputOffset, inputCount, outputBuffer, 0);
			return outputBuffer;
		}

		public void Transform(Stream input, Stream output)
		{
			if (input == null) { throw new ArgumentNullException("input"); }
			if (output == null) { throw new ArgumentNullException("output"); }
			byte[] buffer = new byte[8192];
			while (true)
			{
				int count = input.Read(buffer, 0, buffer.Length);
				if (count == 0)
				{
					break;
				}
				TransformCore(buffer, 0, count, buffer, 0);
				output.Write(buffer, 0, count);
			}
		}

		protected static void Swap(byte[] buffer, int i, int j)
		{
			byte temp = buffer[i];
			buffer[i] = buffer[j];
			buffer[j] = temp;
		}
	}
}
