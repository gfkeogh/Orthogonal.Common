using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests
{
	public enum CipherType
	{
		Vigenere,
		RC4,
		Spritz,
		VMPCR
	}

	[TestClass]
	public class StreamCipherTests : FixtureBase
	{
		[TestMethod]
		public void StreamCipher_010_RC4_Vectors()
		{
			TestRc4Vector("Key", "Plaintext", "BBF316E8D940AF0AD3");
			TestRc4Vector("Wiki", "pedia", "1021BF0420");
			TestRc4Vector("Secret", "Attack at dawn", "45A01F645FC35B383552544B9BF5");
		}

		[TestMethod]
		public void StreamCipher_020_VMPCR_Vectors()
		{
			TestVmpcrVector(new byte[] { 11, 22, 33, 144, 155, 166, 233, 244, 255 }, new byte[] { 255, 250, 200, 150, 100, 50, 5, 1 });
		}

		[TestMethod]
		public void StreamCipher_030_Roundtrip_File()
		{
			RoundTrip(CipherType.Vigenere);
			RoundTrip(CipherType.RC4);
			RoundTrip(CipherType.Spritz);
			RoundTrip(CipherType.VMPCR);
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

		void TestVmpcrVector(byte[] key, byte[] iv)
		{
			var vmpr = new VMPCR(key, iv);
			vmpr.Dump();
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
#pragma warning disable CS0618 // Type or member is obsolete
				return new Vigenere(key);
#pragma warning restore CS0618 // Type or member is obsolete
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
				return new VMPCR(key, new byte[] { 255, 250, 200, 150, 100, 100, 5, 1 });
			}
		}

		static string ToHex(byte[] buffer)
		{
			return string.Format("{0}", BitConverter.ToString(buffer).Replace("-", ""));
		}

		#endregion
	}
}
