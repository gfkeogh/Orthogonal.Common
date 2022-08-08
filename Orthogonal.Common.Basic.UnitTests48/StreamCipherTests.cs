using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.StreamCipher;

namespace Orthogonal.Common.Basic.UnitTests48
{
	public enum CipherType
	{
		Vigenere,
		RC4,
		Spritz
	}

	[TestClass]
	public class StreamCipherTests : FixtureBase
	{
		[TestMethod]
		public void T010_RC4_Vectors()
		{
			TestRc4Vector("Key", "Plaintext", "BBF316E8D940AF0AD3");
			TestRc4Vector("Wiki", "pedia", "1021BF0420");
			TestRc4Vector("Secret", "Attack at dawn", "45A01F645FC35B383552544B9BF5");
		}

		[TestMethod]
		public void T020_Roundtrip_File()
		{
			RoundTrip(CipherType.Vigenere);
			RoundTrip(CipherType.RC4);
			RoundTrip(CipherType.Spritz);
		}

		#region Private Helpers

		void TestRc4Vector(string key, string plaintext, string expected)
		{
			var rc4 = new RC4(Encoding.ASCII.GetBytes(key));
			byte[] plain = Encoding.ASCII.GetBytes(plaintext);
			byte[] cipher = rc4.Transform(plain, 0, plain.Length);
			string hex = ToHex(cipher);
			Trace("{0} + {1} -->\n  {2}\n  {3}", key, plaintext, hex, expected);
			Assert.AreEqual(hex, expected);
		}

		void RoundTrip(CipherType type)
		{
			var streamer = MakeCipher(type, Encoding.ASCII.GetBytes("XYZZY is the secret key"));
			using (var input = new FileStream(Resolve(@"data\SecretFile-1.txt"), FileMode.Open, FileAccess.Read))
			using (var output = new FileStream(Resolve(@"data\Encrypted-" + type + ".bin"), FileMode.Create, FileAccess.Write))
			{
				streamer.Transform(input, output);
			}
			streamer.Reset();
			byte[] buff = File.ReadAllBytes(Resolve(@"data\Encrypted-" + type + ".bin"));
			Trace("{0,8} --> {1}", type, ToHex(buff.Take(64).ToArray()));
			using (var input = new FileStream(Resolve(@"data\Encrypted-" + type + ".bin"), FileMode.Open, FileAccess.Read))
			using (var output = new FileStream(Resolve(@"data\Decrypted-" + type + ".txt"), FileMode.Create, FileAccess.Write))
			{
				streamer.Transform(input, output);
			}
			string s1 = File.ReadAllText(Resolve(@"data\SecretFile-1.txt"));
			string s2 = File.ReadAllText(Resolve(@"data\Decrypted-" + type + ".txt"));
			Assert.AreEqual(s1, s2);
		}

		static IStreamCipher MakeCipher(CipherType type, byte[] key)
		{
			if (type == CipherType.Vigenere)
			{
				return new Vigenere(key);
			}
			else if (type == CipherType.RC4)
			{
				return new RC4(key);
			}
			else if (type == CipherType.Spritz)
			{
				return new Spritz(key);
			}
			else
			{
				throw new NotSupportedException($"Cipher type {type}");
			}
		}

		static string ToHex(byte[] buffer)
		{
			return string.Format("{0}", BitConverter.ToString(buffer).Replace("-", ""));
		}

		#endregion
	}
}
