using System;
using System.IO;

namespace Orthogonal.Common.Basic.StreamCipher
{
	/// <summary>
	/// An interface to define the basic common functionality of a stream cipher.
	/// </summary>
	public interface IStreamCipher
	{
		/// <summary>
		/// Gets the key of the current stream cipher instance.
		/// </summary>
		byte[] Key { get; }
		/// <summary>
		/// Gets the initialisation vector of the current stream cipher instance.
		/// </summary>
		byte[] IV { get; }
		/// <summary>
		/// Stream cipher implementations must override this abstract method to
		/// implement the actual encrypt/decrypt processing.
		/// </summary>
		void TransformCore(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset);
		/// <summary>
		/// Transforms data from an input stream to an output stream.
		/// </summary>
		void Transform(Stream input, Stream output);
		/// <summary>
		/// Resets the class to the state it was in when first constructed. This method
		/// is called by the class constructor.
		/// </summary>
		void Reset();
	}
}
