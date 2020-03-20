using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Defines how data will be compressed before being encrypted with the <see cref="CustomEncryptor"/> class.
	/// </summary>
	public enum CustomCompressMethod
	{
		/// <summary>
		/// No compression.
		/// </summary>
		None,
		/// <summary>
		/// Compress using the defalte algorithm.
		/// </summary>
		Deflate
	}

	/// <summary>
	/// <para>A utility class that encrypts and decrypts data to-and-from a custom self-describing
	/// format using 128-bit <a href="https://msdn.microsoft.com/en-us/library/system.security.cryptography.aes(v=vs.100).aspx">AES</a>.
	/// <i>The class was created purely as a technical exercise and is not intended to be used in production.</i></para>
	/// </summary>
	/// <remarks>
	/// <para>The custom encrypted format contains the following:</para>
	/// <list type="bullet">
	/// <item><description>A 4-byte header of the ASCII characters 'ENCR'.</description></item>
	/// <item><description>A 4-byte little-endian length of the following XML element in bytes.</description></item>
	/// <item><description>A utf-8 encoded XML element of metadata describing the encrypted data.</description></item>
	/// <item><description>The encrypted data.</description></item>
	/// </list>
	/// <para>This class is somewhat experimental and was created as a technical exercise. A similar technique
	/// of encryption using a special buffer format was previously attempted in the <see cref="CryptoUtils"/> class.
	/// However, the old format contained some fixed length binary header data and was not extensible. All of the old
	/// methods have been marked as Obsolete. The new format uses an XML element in the header area to provide metadata
	/// about the encrypted data.</para>
	/// <para>The <c>ENCR</c> file format is a custom one and is not recognised by any well-known libraries. For real-world
	/// exchange of encrypted data it is recommended that you use a commerical plug-in for email systems or the
	/// <a href="https://en.wikipedia.org/wiki/PKZIP" target="_blank">PKZIP</a> utility v6.0 or later which support AES encryption.</para>
	/// </remarks>
	public static class CustomEncryptor
	{
		public const string EncrMagic = "ENCR";
		public const string EncrExtension = ".encr";
		public const int EncrVersion = 1;

		#region Encryption

		/// <summary>
		/// Encrypts a file to a another file in the same folder with the '.encr' extension.
		/// Files that are already encrypted are skipped.
		/// </summary>
		/// <param name="inputFilename">File name containing plaintext to encrypt.</param>
		/// <param name="compressMethod">An enumerated value indicated how data will be compress before encryption.</param>
		/// <param name="key">The encryption key.</param>
		/// <param name="comment">An optional comment to added the encrypted metadata.</param>
		/// <returns>True if the <paramref name="inputFilename"/> was encrypted, False if it was already encrypted.</returns>
		public static bool Encrypt(string inputFilename, CustomCompressMethod compressMethod, byte[] key, string comment)
		{
			return Encrypt(inputFilename, inputFilename + "." + EncrMagic.ToLower(), compressMethod, key, comment);
		}

		/// <summary>
		/// Encrypts a file to another file. Files that are already encrypted are skipped.
		/// </summary>
		/// <param name="inputFilename">File name containing plaintext to encrypt.</param>
		/// <param name="outputFilename">Output encrypted file name.</param>
		/// <param name="compressMethod">An enumerated value indicated how data will be compress before encryption.</param>
		/// <param name="key">The encryption key.</param>
		/// <param name="comment">An optional comment to added the encrypted metadata.</param>
		/// <returns>True if the <paramref name="inputFilename"/> was encrypted, False if it was already encrypted.</returns>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="inputFilename"/> or <paramref name="outputFilename"/>
		/// parameters are null.</exception>
		public static bool Encrypt(string inputFilename, string outputFilename, CustomCompressMethod compressMethod, byte[] key, string comment)
		{
			if (inputFilename == null) { throw new ArgumentNullException("inputFilename"); }
			if (outputFilename == null) { throw new ArgumentNullException("outputFilename"); }
			using (var source = new FileStream(inputFilename, FileMode.Open, FileAccess.Read))
			{
				byte[] buff = new byte[EncrMagic.Length];
				int count = source.Read(buff, 0, buff.Length);
				string magic = Encoding.ASCII.GetString(buff, 0, count);
				if (magic == EncrMagic)
				{
					// Skip files that are already encrypted.
					return false;
				}
				if (buff[0] == 0x50 && buff[1] == 0x4b && buff[2] == 0x03 && buff[3] == 0x04)
				{
					// The input is a ZIP file, force no compression.
					compressMethod = CustomCompressMethod.None;
				}
				source.Position = 0;
				string outPath = Path.GetDirectoryName(outputFilename);
				if (outPath == "")
				{
					outPath = ".";
				}
				if (!Directory.Exists(outPath))
				{
					Directory.CreateDirectory(outPath);
				}
				using (var target = new FileStream(outputFilename, FileMode.Create, FileAccess.Write))
				{
					Encrypt(source, target, compressMethod, key, comment);
				}
				return true;
			}
		}

		/// <summary>
		/// Encrypts an input stream to an output stream.
		/// </summary>
		/// <param name="source">The source (input) stream.</param>
		/// <param name="target">The target (output) stream.</param>
		/// <param name="compressMethod">The enumerated value specifying how the data is compressed before encryption.</param>
		/// <param name="key">A byte array encryption key. The array may be any length, it will be zero-padded or XOR 'folded'
		/// to the internally required key length which is currently fixed at 128 bits (16 bytes).</param>
		/// <param name="comment">An optional comment to add to the encrypted file metadata.</param>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="source"/>, <paramref name="target"/> or <paramref name="key"/>
		/// arguments are null.</exception>
		public static void Encrypt(Stream source, Stream target, CustomCompressMethod compressMethod, byte[] key, string comment)
		{
			if (source == null) { throw new ArgumentNullException("source"); }
			if (target == null) { throw new ArgumentNullException("target"); }
			if (key == null) { throw new ArgumentNullException("key"); }
			using (var aes = Aes.Create())
			{
				aes.KeySize = aes.LegalKeySizes[0].MinSize;
				int legalSize = aes.KeySize / 8;
				byte[] goodkey = FixKey(key, legalSize);
				byte[] keyhash = null;
				using (var hasher = SHA1.Create())
				{
					keyhash = hasher.ComputeHash(goodkey);
				}
				target.Write(Encoding.ASCII.GetBytes(EncrMagic), 0, EncrMagic.Length);
				var meta = new XElement("metadata",
					new XAttribute("version", EncrVersion),
					new XElement("compressMethod", compressMethod),
					new XElement("cryptoClass", aes.GetType().Name),
					new XElement("keyHash", Convert.ToBase64String(keyhash)),
					new XElement("iv", Convert.ToBase64String(aes.IV)),
					new XElement("keySize", aes.KeySize),
					new XElement("mode", aes.Mode),
					new XElement("padding", aes.Padding),
					new XElement("utc", DateTime.UtcNow),
					new XElement("machine", Environment.MachineName),
					new XElement("user", Environment.UserName),
					comment == null ? null : new XElement("comment", comment)
				);
				using (var ms = new MemoryStream())
				{
					using (var writer = new XmlTextWriter(ms, new UTF8Encoding(false)))
					{
						meta.WriteTo(writer);
						writer.Flush();
						byte[] xmlbuff = ms.ToArray();
						target.Write(BitConverter.GetBytes(xmlbuff.Length), 0, 4);
						target.Write(xmlbuff, 0, xmlbuff.Length);
					}
				}

				using (var trans = aes.CreateEncryptor(goodkey, aes.IV))
				{
					using (var cstream = new CryptoStream(target, trans, CryptoStreamMode.Write))
					{
						if (compressMethod == CustomCompressMethod.Deflate)
						{
							using (var deflater = new DeflateStream(cstream, CompressionMode.Compress))
							{
								source.CopyTo(deflater);
							}
						}
						else
						{
							source.CopyTo(cstream);
						}
					}
				}
			}
		}

		#endregion

		#region Decryption

		/// <summary>
		/// Descrypts a source Stream to a target Stream. The source Stream must be in the custom format.
		/// </summary>
		/// <param name="source">Source Stream of custom encrypted data.</param>
		/// <param name="target">Target Stream to receive decrypted data.</param>
		/// <param name="key">The decryption key buffer.</param>
		/// <exception cref="InvalidOperationException">Thrown if the input stream data cannot be recognised
		/// as the custom encrypted format.</exception>
		/// <exception cref="NotSupportedException">Thrown if the custom encrypted input stream has an
		/// unsupported version number.</exception>
		public static void Decrypt(Stream source, Stream target, byte[] key)
		{
			if (source == null) { throw new ArgumentNullException("source"); }
			if (target == null) { throw new ArgumentNullException("target"); }
			if (key == null) { throw new ArgumentNullException("key"); }
			byte[] magicBuff = new byte[EncrMagic.Length];
			int count = source.Read(magicBuff, 0, magicBuff.Length);
			string magicText = Encoding.ASCII.GetString(magicBuff, 0, count);
			if (magicText != EncrMagic)
			{
				throw new InvalidOperationException("Unrecognised format (header)");
			}
			byte[] lenBuff = new byte[4];
			count = source.Read(lenBuff, 0, lenBuff.Length);
			if (count != 4)
			{
				throw new InvalidOperationException("Unrecognised format (metadata length)");
			}
			int metaLength = BitConverter.ToInt32(lenBuff, 0);
			byte[] metaBuffer = new byte[metaLength];
			source.Read(metaBuffer, 0, metaBuffer.Length);
			string rawxml = Encoding.UTF8.GetString(metaBuffer);
			var meta = XElement.Parse(rawxml);
			int version = (int)meta.Attribute("version");
			if (version != EncrVersion)
			{
				throw new NotSupportedException($"Unsupported format (metadata version {version})");
			}
			var compressMethod = (CustomCompressMethod)Enum.Parse(typeof(CustomCompressMethod), (string)meta.Element("compressMethod"));
			byte[] iv = Convert.FromBase64String((string)meta.Element("iv"));
			int keySize = (int)meta.Element("keySize");
			using (var aes = Aes.Create())
			{
				aes.KeySize = keySize;
				byte[] goodkey = FixKey(key, aes.KeySize / 8);
				using (var trans = aes.CreateDecryptor(goodkey, iv))
				{
					using (var cstream = new CryptoStream(source, trans, CryptoStreamMode.Read))
					{
						if (compressMethod == CustomCompressMethod.Deflate)
						{
							using (var deflater = new DeflateStream(cstream, CompressionMode.Decompress))
							{
								deflater.CopyTo(target);
							}
						}
						else
						{
							cstream.CopyTo(target);
						}
					}
				}
			}
		}

		/// <summary>
		/// Decrypts a source file of data in the custom format to a plaintext target file.
		/// </summary>
		/// <param name="sourceFilename">Source filename containing custom encrypted data.</param>
		/// <param name="targetFilename">Target filename to receive decrypted data.</param>
		/// <param name="key">The decryption key buffer.</param>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="sourceFilename"/> or
		/// <paramref name="targetFilename"/> parameters are null.</exception>
		public static void Decrypt(string sourceFilename, string targetFilename, byte[] key)
		{
			if (sourceFilename == null) { throw new ArgumentNullException("sourceFilename"); }
			if (targetFilename == null) { throw new ArgumentNullException("targetFilename"); }
			using (var source = new FileStream(sourceFilename, FileMode.Open, FileAccess.Read))
			using (var target = new FileStream(sourceFilename, FileMode.Create, FileAccess.Write))
			{
				Decrypt(source, target, key);
			}
		}

		#endregion

		#region Private

		static byte[] FixKey(byte[] key, int legalSize)
		{
			if (key.Length == legalSize)
			{
				return key;
			}
			byte[] goodkey = new byte[legalSize];
			if (key.Length > legalSize)
			{
				// Fold down the key that is GT the minimum legal size
				for (int i = 0; i < key.Length; i++)
				{
					goodkey[i % goodkey.Length] ^= key[i];
				}
			}
			else
			{
				// Zero pad the key that is LT the minimum legal size
				Buffer.BlockCopy(key, 0, goodkey, 0, key.Length);
			}
			return goodkey;
		}

		#endregion
	}
}
