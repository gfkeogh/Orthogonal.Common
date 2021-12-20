using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A utility class of convenient methods related to cryptography and hashing.
	/// The class internally instantiates the required cryptographic classes upon
	/// first use and it will dispose them when this class is disposed.
	/// </summary>
	public partial class CryptoUtils : IDisposable
	{
		static readonly byte[] S0 =
		{
			0xe2, 0x04, 0x4f, 0x89, 0x3d, 0xd5, 0x66, 0x1b
		};

		#region Traditional Crypto Methods

		/// <summary>
		/// Encrypts a buffer to a buffer using 128-bit AES. The IV and Key are specified as arguments.
		/// </summary>
		/// <param name="plainData">The data buffer to be encrypted.</param>
		/// <param name="iv">The IV buffer (any length is acceptable).</param>
		/// <param name="key">The Key buffer (any length is acceptable).</param>
		/// <returns>An encrypted buffer.</returns>
		public byte[] Encrypt(byte[] plainData, byte[] iv, byte[] key)
		{
			if (plainData == null) { throw new ArgumentNullException("plainData"); }
			if (iv == null) { throw new ArgumentNullException("iv"); }
			if (key == null) { throw new ArgumentNullException("key"); }
			using (var aes = Aes.Create())
			{
				aes.KeySize = aes.LegalKeySizes[0].MinSize;
				byte[] foldkey = FoldBuffer(key, aes.KeySize / 8);
				byte[] foldiv = FoldBuffer(iv, aes.BlockSize / 8);
				using (var trans = aes.CreateEncryptor(foldkey, foldiv))
				{
					using (var target = new MemoryStream())
					{
						using (var cstream = new CryptoStream(target, trans, CryptoStreamMode.Write))
						{
							cstream.Write(plainData, 0, plainData.Length);
							cstream.FlushFinalBlock();
						}
						return target.ToArray();
					}
				}
			}
		}

		/// <summary>
		/// Encrypts a buffer to a buffer using 128-bit AES. The IV and Key are derived from a string password argument.
		/// </summary>
		/// <param name="plainData">The plaintext data buffer to be encrypted.</param>
		/// <param name="password">The password string from which to derive the IV and Key for encryption.</param>
		/// <returns>An encrypted buffer.</returns>
		public byte[] Encrypt(byte[] plainData, string password)
		{
			if (password == null) { throw new ArgumentNullException("password"); }
			byte[] buff = DeriveBytes(32, password);
			byte[] iv = new byte[16];
			byte[] key = new byte[16];
			Buffer.BlockCopy(buff, 0, iv, 0, 16);
			Buffer.BlockCopy(buff, 16, key, 0, 16);
			return Encrypt(plainData, iv, key);
		}

		/// <summary>
		/// Encrypts a string to a base-64 encoded string.
		/// </summary>
		/// <param name="plainText">The plain text string to encrypt.</param>
		/// <param name="password">The password string from which to derive the IV and Key for encryption.</param>
		/// <returns>A base-64 encoded string.</returns>
		public string Encrypt(string plainText, string password)
		{
			if (plainText == null) { throw new ArgumentNullException("plainText"); }
			return Convert.ToBase64String(Encrypt(FromString(plainText), password));
		}

		/// <summary>
		/// Decrypts a buffer to a buffer using 128-bit AES. The IV and Key are specified as arguments.
		/// </summary>
		/// <param name="encryptedData">The buffer to decrypt.</param>
		/// <param name="iv">The IV buffer (any length is acceptable).</param>
		/// <param name="key">The Key buffer (any length is acceptable).</param>
		/// <returns>A decrypted buffer.</returns>
		public byte[] Decrypt(byte[] encryptedData, byte[] iv, byte[] key)
		{
			if (encryptedData == null) { throw new ArgumentNullException("encryptedData"); }
			if (iv == null) { throw new ArgumentNullException("iv"); }
			if (key == null) { throw new ArgumentNullException("key"); }
			using (var aes = Aes.Create())
			{
				aes.KeySize = aes.LegalKeySizes[0].MinSize;
				byte[] foldkey = FoldBuffer(key, aes.KeySize / 8);
				byte[] foldiv = FoldBuffer(iv, aes.BlockSize / 8);
				using (var trans = aes.CreateDecryptor(foldkey, foldiv))
				{
					using (var target = new MemoryStream())
					{
						using (var source = new MemoryStream(encryptedData))
						{
							using (var cstream = new CryptoStream(source, trans, CryptoStreamMode.Read))
							{
								cstream.CopyTo(target);
							}
							return target.ToArray();
						}
					}
				}
			}
		}

		/// <summary>
		/// Decrypts a buffer to a buffer using 128-bit AES. The IV and Key are derived from a string password argument.
		/// </summary>
		/// <param name="encryptedData">The encrypted data buffer to be decrypted.</param>
		/// <param name="password">The password string from which to derive the IV and Key for dencryption.</param>
		/// <returns>A decrypted buffer.</returns>
		public byte[] Decrypt(byte[] encryptedData, string password)
		{
			if (password == null) { throw new ArgumentNullException("password"); }
			byte[] buff = DeriveBytes(32, password);
			byte[] iv = new byte[16];
			byte[] key = new byte[16];
			Buffer.BlockCopy(buff, 0, iv, 0, 16);
			Buffer.BlockCopy(buff, 16, key, 0, 16);
			return Decrypt(encryptedData, iv, key);
		}

		/// <summary>
		/// Converts an arbitrary sized buffer to a desired size by XOR <i>folding</i> down to a shorter
		/// length or by zero padding to a longer length.
		/// </summary>
		/// <param name="data">The data buffer to be folder or padded.</param>
		/// <param name="desiredSize">The desired size of the converted buffer.</param>
		/// <returns>A folded or padded buffer.</returns>
		public static byte[] FoldBuffer(byte[] data, int desiredSize)
		{
			if (data.Length == desiredSize)
			{
				//Console.WriteLine("\u25ba OK <{0}>{1}", data.Length, BitConverter.ToString(data).Replace("-", ""));
				return data;
			}
			byte[] fixbuff = new byte[desiredSize];
			if (data.Length < desiredSize)
			{
				Buffer.BlockCopy(data, 0, fixbuff, 0, data.Length);
			}
			else
			{
				for (int i = 0; i < data.Length; i++)
				{
					fixbuff[i % desiredSize] ^= data[i];
				}
			}
			//Console.WriteLine("\u25ba FOLD <{0}>{1} -> <{2}>{3}", data.Length, BitConverter.ToString(data).Replace("-", ""), fixbuff.Length, BitConverter.ToString(fixbuff).Replace("-", ""));
			return fixbuff;
		}

		#endregion

		#region Hashing Primitives

		/// <summary>
		/// Hashes a buffer to a 16 byte buffer using the weaker MD5 algorithm.
		/// </summary>
		public byte[] HashBufferToBufferWeak(byte[] buffer)
		{
			return WeakHasher.ComputeHash(buffer);
		}

		/// <summary>
		/// Hashes a buffer to a 20 byte buffer using the stronger SHA1 algorithm.
		/// </summary>
		public byte[] HashBufferToBufferStrong(byte[] buffer)
		{
			return StrongHasher.ComputeHash(buffer);
		}

		/// <summary>
		/// Hashes a buffer to a base64 string using the weaker MD5 algorithm.
		/// </summary>
		public string HashBufferToBase64Weak(byte[] buffer)
		{
			return Convert.ToBase64String(HashBufferToBufferWeak(buffer));
		}

		/// <summary>
		/// Hashes a buffer to a base64 string using the stronger SHA1 algorithm.
		/// </summary>
		public string HashBufferToBase64Strong(byte[] buffer)
		{
			return Convert.ToBase64String(HashBufferToBufferStrong(buffer));
		}

		/// <summary>
		/// Hashes a string to a 16 byte buffer using the weaker MD5 algorithm.
		/// </summary>
		public byte[] HashStringWeak(string s)
		{
			return HashBufferToBufferWeak(FromString(s));
		}

		/// <summary>
		/// Hashes a string to a 20 byte buffer using the stronger SHA1 algorithm.
		/// </summary>
		public byte[] HashStringStrong(string s)
		{
			return HashBufferToBufferStrong(FromString(s));
		}

		/// <summary>
		/// Hashes a buffer to a 16 byte buffer using the weaker MD5 algorithm and then folds
		/// the hash buffer down to 4 bytes to create an Int32 return value.
		/// </summary>
		/// <remarks>The MD5 algorithm was not meant to be used this way and it is highly
		/// recommended that the 32-bit CRC algorithm be used instead.</remarks>
		[Obsolete("Use Crc32 instead")]
		public int HashBufferToIntWeak(byte[] buffer)
		{
			return BufferToInt(FoldBuffer(HashBufferToBufferWeak(buffer), sizeof(int)));
		}

		/// <summary>
		/// Hashes a buffer to a 16 byte buffer using the weaker MD5 algorithm and then folds
		/// the hash buffer down to 8 bytes to create an Int64 return value.
		/// </summary>
		/// <remarks>The MD5 algorithm was not meant to be used this way and it is highly
		/// recommended that the 64-bit CRC algorithm be used instead.</remarks>
		[Obsolete("Use Crc64 instead")]
		public long HashBufferToLongWeak(byte[] buffer)
		{
			return BufferToLong(FoldBuffer(HashBufferToBufferWeak(buffer), sizeof(long)));
		}

		#endregion

		#region Hashing Complex

		/// <summary>
		/// Calculates a 64-bit checksum of a variable length array of any objects, including arrays
		/// of other objects. Processing can be case insensitive or not.
		/// </summary>
		/// <remarks>Each object being processed must have a unique representation when
		/// converted to a culture-neutral string. The string representations of all objects
		/// are joined to produce the hash result.</remarks>
		public long HashAnything(bool ignoreCase, params object[] args)
		{
			List<string> parts = new List<string>();
			foreach (object arg in args)
			{
				if (arg == null)
				{
					parts.Add("NULL");
				}
				else if (DBNull.Value.Equals(arg))
				{
					parts.Add("DBNull");
				}
				else if (arg is byte[])
				{
					parts.Add(BitConverter.ToString((byte[])arg).Replace("-", ""));
				}
				else if (arg.GetType().IsArray)
				{
					Array arr = (Array)arg;
					if (arr.Rank != 1)
					{
						throw new NotSupportedException("HashAnything containing multi-dimensional array");
					}
					for (int i = 0; i < arr.Length; i++)
					{
						parts.Add(string.Format("{0}:{1}", i, HashOneThing(ignoreCase, arr.GetValue(i))));
					}
				}
				else
				{
					parts.Add(HashOneThing(ignoreCase, arg));
				}
			}
			string concat = string.Join("+", parts.ToArray());
			return (long)CrcInt64.ComputeChecksum(Encoding.UTF8.GetBytes(concat));
		}

		static string HashOneThing(bool ignoreCase, object arg)
		{
			var conv = TypeDescriptor.GetConverter(arg);
			string s = conv.ConvertToInvariantString(arg);
			if (ignoreCase)
			{
				s = s.ToUpperInvariant();
			}
			return s;
		}

		#endregion

		#region Derive Bytes

		/// <summary>
		/// Derives a specific number of bytes from a password buffer and a default salt buffer.
		/// </summary>
		public byte[] DeriveBytes(int cb, byte[] passwordBuffer)
		{
			return DeriveBytes(cb, passwordBuffer, S0);
		}

		/// <summary>
		/// Derives a specific number of bytes from a password buffer and a salt buffer.
		/// </summary>
		public byte[] DeriveBytes(int cb, byte[] passwordBuffer, byte[] salt)
		{
			using (var deriver = GetDeriver(passwordBuffer, salt))
			{
				return deriver.GetBytes(cb);
			}
		}

		/// <summary>
		/// Derives a specific number of bytes from a password string and a default salt buffer.
		/// </summary>
		public byte[] DeriveBytes(int cb, string password)
		{
			return DeriveBytes(cb, password, S0);
		}

		/// <summary>
		/// Derives a specific number of bytes from a password string and a salt buffer.
		/// </summary>
		public byte[] DeriveBytes(int cb, string password, byte[] salt)
		{
			using (var deriver = GetDeriver(password, salt))
			{
				return deriver.GetBytes(cb);
			}
		}

		#endregion

#if !NETSTANDARD2_0
		#region SNK File

		/// <summary>
		/// A static method that generates a new SNK file.
		/// </summary>
		/// <remarks>Uses the StrongNameKeyGen API from mscoree.dll to generate a new SNK
		/// file with randomly generated RSA data. See <a href="http://blogs.msdn.com/shawnfa/archive/2004/07/09/178902.aspx"
		/// target="_blank">Generating StrongName Keys</a>. Thanks to the authors of the
		/// <a href="http://blogs.msdn.com/shawnfa/archive/2004/07/09/178902.aspx" target="_blank">.NET Security Blog</a>
		/// for the sample code on how to create SNK data using native calls into the Framework library.</remarks>
		/// <param name="filename">The name of the file to generate.</param>
		public static void GenerateSnkFile(string filename)
		{
			bool createdKey = StrongNameKeyGen(null, 0, out IntPtr keyBlob, out long generatedSize);
			if (!createdKey)
			{
				Marshal.ThrowExceptionForHR(StrongNameErrorInfo());
			}
			byte[] key = new byte[generatedSize];
			Marshal.Copy(keyBlob, key, 0, (int)generatedSize);
			StrongNameFreeBuffer(keyBlob);
			File.WriteAllBytes(filename, key);
		}
		
		[DllImport("mscoree.dll")]
		public static extern bool StrongNameKeyGen(
			[MarshalAs(UnmanagedType.LPWStr)]string wszKeyContainer,
			int dwFlags,
			[Out]out IntPtr ppbKeyBlob,
			[Out]out long pcbKeyBlob
		);

		[DllImport("mscoree.dll")]
		public extern static void StrongNameFreeBuffer(IntPtr pbMemory);

		[DllImport("mscoree.dll")]
		public extern static int StrongNameErrorInfo();

		#endregion
#endif

		#region Random

		/// <summary>
		/// Fills a buffer with cryptographically strong random bytes.
		/// </summary>
		public void GetRandomBytes(byte[] buffer)
		{
			RNG.GetBytes(buffer);
		}

		/// <summary>
		/// Returns a buffer with a specified number of cryptographically strong random bytes.
		/// </summary>
		public byte[] GetRandomBytes(int count)
		{
			byte[] buff = new byte[count];
			RNG.GetBytes(buff);
			return buff;
		}

		/// <summary>
		/// Asynchronously downloads random bytes from the <a href="https://qrng.anu.edu.au/" target="_blank">ANU Quantum Random Numbers Server</a>.
		/// </summary>
		/// <param name="count">The number of random bytes to download. The count must be in the inclusive range
		/// 1 to 262144 (256 KB) which is the current upper limit.</param>
		/// <param name="uriPattern">An optional string pattern that formats the <see cref="Uri"/> used to
		/// call the web service. The <c>{0}</c> and <c>{1}</c> tokens will be replaced with the internally calculated block size
		/// and array length respectively.</param>
		/// <returns>The Task object representing the asynchronous operation. The Result property on the Task object
		/// returns the byte array.</returns>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="count"/> is not in the range 1 to 262144.</exception>
		/// <exception cref="Exception">Thrown if the return value from the service call does not indicate success.
		/// This generally indicates that the <paramref name="count"/> value exceeds the limits of the web service.</exception>
		/// <remarks>Other unpredictable exceptions may result due to network or web service errors.</remarks>
		public Task<byte[]> GetRealRandomBytes(int count, string uriPattern = "https://qrng.anu.edu.au/API/jsonI.php?type=hex16&size={0}&length={1}")
		{
			const int MaxArrayCount = 1024;     // This is specified by the ANU
			const int MinBlockLength = 16;      // Our choice to avoid too many small blocks
			const int MaxBlockLength = 256;     // Our choice which limits the max data returnable
			if (count < 1 || count > (MaxArrayCount * MaxBlockLength))
			{
				throw new ArgumentOutOfRangeException("count", $"Valid count range is 1 to {MaxArrayCount * MaxBlockLength}");
			}
			var tcs = new TaskCompletionSource<byte[]>();
			var client = new WebClient();
			client.OpenReadCompleted += (s, e) =>
			{
				var ser = new DataContractJsonSerializer(typeof(RandResponse));
				try
				{
					var rr = (RandResponse)ser.ReadObject(e.Result);
					if (!rr.success)
					{
						tcs.SetException(new Exception($"Quantum random number web service failed to return {count} bytes"));
					}
					else
					{
						string joinhex = string.Join("", rr.data);
						byte[] bytes = Enumerable.Range(0, count).Select(n => Convert.ToByte(joinhex.Substring(n * 2, 2), 16)).ToArray();
						tcs.SetResult(bytes);
					}
				}
				catch (Exception ex)
				{
					tcs.SetException(ex);
				}
				finally
				{
					((WebClient)s).Dispose();
				}
			};
#region ------------------- Best Calculation (duplicated in QuantumStream) -------------------
			int minBlockLen = Math.Min(count, MinBlockLength);
			var query = from blockLen in Enumerable.Range(minBlockLen, MaxBlockLength - minBlockLen + 1)
						let quot = count / blockLen
						let rem = count % blockLen
						let arrayCount = rem > 0 ? quot + 1 : quot
						let waste = (blockLen * arrayCount) - count
						where arrayCount <= MaxArrayCount
						select new { blockLen, arrayCount, waste };
			var candidates = query.OrderBy(q => q.waste).ThenByDescending(q => q.blockLen);
			var best = candidates.FirstOrDefault();
			if (best == null)
			{
				throw new ArgumentOutOfRangeException(nameof(count));
			}
#endregion
			string fullUri = string.Format(CultureInfo.InvariantCulture, uriPattern, best.blockLen, best.arrayCount);
			client.OpenReadAsync(new Uri(fullUri));
			return tcs.Task;
		}

		/// <summary>
		/// This class is only used internally to serialize a response from the Quantum service.
		/// Duplicated in QuantumStream.
		/// </summary>
		[DataContract]
		sealed class RandResponse
		{
			[DataMember]
#pragma warning disable IDE1006 // Naming Styles
			public string type { get; set; }
			[DataMember]
			public int length { get; set; }
			[DataMember]
			public int size { get; set; }
			[DataMember]
			public string[] data { get; set; }
			[DataMember]
			public bool success { get; set; }
#pragma warning restore IDE1006 // Naming Styles
			public override string ToString()
			{
				return $"[{success},{type},{length},{size},{data?.Length}]";
			}
		}

		/// <summary>
		/// Gets a cryptographically strong random Int32.
		/// </summary>
		public int GetRandomInt()
		{
			return BufferToInt(GetRandomBytes(4));
		}

		/// <summary>
		/// Gets a cryptographically strong random Int64;
		/// </summary>
		public long GetRandomLong()
		{
			return BufferToLong(GetRandomBytes(8));
		}

		/// <summary>
		/// Gets a Guid containing cryptographically strong random bytes (it is not a V1 or V4 Guid).
		/// </summary>
		public Guid GetRandomGuid()
		{
			return new Guid(GetRandomBytes(16));
		}

#endregion

#region Miscellaneous

		/// <summary>
		/// Counts the number of 1 bits in a Uint32 value. See <a href="http://en.wikipedia.org/wiki/Hamming_weight">Hamming Weight</a>.
		/// </summary>
		/// <param name="i">The Uint32 value to inspect.</param>
		/// <returns>The number of 1 bits.</returns>
		[CLSCompliant(false)]
		public static int HammingWeight(uint i)
		{
			i -= ((i >> 1) & 0x55555555);
			i = (i & 0x33333333) + ((i >> 2) & 0x33333333);
			return (int)((((i + (i >> 4)) & 0x0F0F0F0F) * 0x01010101) >> 24);
		}

		static int BufferToInt(byte[] buffer)
		{
			return BitConverter.ToInt32(buffer, 0);
		}

		static long BufferToLong(byte[] buffer)
		{
			return BitConverter.ToInt64(buffer, 0);
		}

		static byte[] FromString(string s)
		{
			return Encoding.Unicode.GetBytes(s);
		}

		static DeriveBytes GetDeriver(byte[] passwordBuffer, byte[] salt)
		{
			return new Rfc2898DeriveBytes(passwordBuffer, salt, 1000);
		}

		static DeriveBytes GetDeriver(string password, byte[] salt)
		{
			return GetDeriver(FromString(password), salt);
		}

#endregion

#region Lazy Properties

		SymmetricAlgorithm _symalg;
		/// <summary>
		/// Gets a lazy constructed reference to a <see cref="SymmetricAlgorithm"/> (currently AES).
		/// </summary>
		public SymmetricAlgorithm SymAlg
		{
			get
			{
				LazyInitializer.EnsureInitialized(ref _symalg, () =>
				{
					return Aes.Create();
				});
				return _symalg;
			}
		}

		HashAlgorithm _strongHasher;
		/// <summary>
		/// Gets a lazy constructed reference to a "stronger" <see cref="HashAlgorithm"/>
		/// (currently SHA1 which produces a 20 byte hash).
		/// </summary>
		public HashAlgorithm StrongHasher
		{
			get
			{
				LazyInitializer.EnsureInitialized(ref _strongHasher, () =>
				{
					return new SHA1Managed();
				});
				return _strongHasher;
			}
		}

		HashAlgorithm _weakHasher;
		/// <summary>
		/// Gets a lazy constructed reference to a "weaker" <see cref="HashAlgorithm"/>
		/// (currently MD5 which produces a 16 byte hash).
		/// </summary>
		public HashAlgorithm WeakHasher
		{
			get
			{
				LazyInitializer.EnsureInitialized(ref _weakHasher, () =>
				{
					return MD5.Create();
				});
				return _weakHasher;
			}
		}

		RandomNumberGenerator _rng;
		/// <summary>
		/// Gets a lazy constructed reference to a cryptographically strong <see cref="RandomNumberGenerator"/>.
		/// </summary>
		public RandomNumberGenerator RNG
		{
			get
			{
				LazyInitializer.EnsureInitialized(ref _rng, () =>
				{
					return RandomNumberGenerator.Create();
				});
				return _rng;
			}
		}

		Crc32 _crc32;
		/// <summary>
		/// Gets a lazy constructed reference to a <see cref="Crc32"/>.
		/// </summary>
		public Crc32 CrcInt32
		{
			get
			{
				LazyInitializer.EnsureInitialized(ref _crc32, () =>
				{
					return new Crc32();
				});
				return _crc32;
			}
		}

		Crc64 _crc64;
		/// <summary>
		/// Gets a lazy constructed reference to a <see cref="Crc64"/>.
		/// </summary>
		public Crc64 CrcInt64
		{
			get
			{
				LazyInitializer.EnsureInitialized(ref _crc64, () =>
				{
					return new Crc64();
				});
				return _crc64;
			}
		}

#endregion

		public void Dispose()
		{
			if (_symalg != null)
			{
				_symalg.Clear();
				_symalg = null;
			}
			if (_strongHasher != null)
			{
				_strongHasher.Clear();
				_strongHasher = null;
			}
			if (_weakHasher != null)
			{
				_weakHasher.Clear();
				_weakHasher = null;
			}
			if (_rng != null)
			{
				_rng.Dispose();
				_rng = null;
			}
		}
	}
}
