using System;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests48
{
	[TestClass]
	public class CryptoTests : FixtureBase
	{
		const int DumpMaxlen = 140;
		const string Password = "XYZZY";
		readonly byte[] Key = new byte[] { 0x45, 0x19, 0xe8, 0x28, 0xea, 0xf6, 0xbe, 0x8b, 0x12, 0x14, 0xaa, 0x7c, 0x38 };
		readonly byte[] Salt = new byte[] { 0x55, 0x55, 0x55, 0x55, 0x55, 0x55, 0x55, 0x55 };
		const string Plaintext = "Attack at dawn!";

		[TestMethod]
		public void T010_Hashing()
		{
			using var crypto = new CryptoUtils();
			Assert.AreEqual("DA39A3EE5E6B4B0D3255BFEF95601890AFD80709", ToHexChars(crypto.HashBufferToBufferStrong(Array.Empty<byte>())));
			Assert.AreEqual("2FD4E1C67A2D28FCED849EE1BB76E7391B93EB12", ToHexChars(crypto.HashBufferToBufferStrong(Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"))));
			byte[] buffer = new byte[1024];
			Dump("buffer", buffer);
			Dump("HashBufferToBufferWeak", crypto.HashBufferToBufferWeak(buffer));
			Dump("HashBufferToBufferStrong", crypto.HashBufferToBufferStrong(buffer));
			Dump("HashBufferToBase64Weak", crypto.HashBufferToBase64Weak(buffer));
			Dump("HashBufferToBufferStrong", crypto.HashBufferToBufferStrong(buffer));
			Dump("HashStringWeak", crypto.HashStringWeak(Plaintext));
			Dump("HashStringStrong", crypto.HashStringStrong(Plaintext));
		}

		[TestMethod]
		public void T020_Hash_Anything()
		{
			var things = new object[]
			{
				false,
				"A string",
				7837703,
				123417863481264L,
				new byte[] { 0xfe, 0x81, 0xd7, 0x01, 0xe5 },
				Guid.Empty,
				new DateTime(1956, 10, 26)
			};
			using var crypto = new CryptoUtils();
			foreach (var thing in things)
			{
				Trace("• {0}", thing);
			}
			long hash = crypto.HashAnything(false, things);
			Dump("HashAnything 1", hash);
		}

		[TestMethod]
		public void T030_Folding()
		{
			using var crypto = new CryptoUtils();
			byte[] fold = CryptoUtils.FoldBuffer(new byte[] { 0x01, 0x01, 0x01, 0x01 }, 4);
			Dump("Fold A", fold);
			Assert.AreEqual("01010101", ToHexChars(fold));

			fold = CryptoUtils.FoldBuffer(new byte[] { 0x01, 0x01, 0x01, 0x01, 0xa0 }, 4);
			Dump("Fold B", fold);
			Assert.AreEqual("A1010101", ToHexChars(fold));

			fold = CryptoUtils.FoldBuffer(new byte[] { 0x01, 0x01, 0x01, 0x01, 0xa0, 0xa0, 0xa0, 0xa0 }, 4);
			Dump("Fold C", fold);
			Assert.AreEqual("A1A1A1A1", ToHexChars(fold));

			fold = CryptoUtils.FoldBuffer(new byte[] { 0x01, 0x01, 0x01, 0x01, 0xa0, 0xa0, 0xa0, 0xa0, 0x03 }, 4);
			Dump("Fold D", fold);
			Assert.AreEqual("A2A1A1A1", ToHexChars(fold));

			var rand = new Random();
			for (int i = 0; i < 20; i++)
			{
				int bufflen = rand.Next(1, 16);
				int foldlen = rand.Next(1, 16);
				var buff = new byte[bufflen];
				rand.NextBytes(buff);
				fold = CryptoUtils.FoldBuffer(buff, foldlen);
				Trace("<{0}>{1} --> <{2}>{3}", buff.Length, ToHexChars(buff), foldlen, ToHexChars(fold));
			}
		}

		[TestMethod]
		public void T040_Derive_Bytes()
		{
			using var crypto = new CryptoUtils();
			byte[] buff = crypto.DeriveBytes(16, Key);
			Dump("DeriveBytes Key", buff);
			buff = crypto.DeriveBytes(16, Password);
			Dump("DeriveBytes Password", buff);
			buff = crypto.DeriveBytes(16, Key, Salt);
			Dump("DeriveBytes Key+Salt", buff);
			buff = crypto.DeriveBytes(16, Password, Salt);
			Dump("DeriveBytes Password+Salt", buff);
		}

		[TestMethod]
		public void T050_HammingWeight()
		{
			uint[] args = new uint[] { 0, 1, 7837703, uint.MaxValue, 255, 256, 257, 0x80808080, 0x7f7f7f7f };
			int[] counts = new int[] { 0, 1, 12, 32, 8, 1, 2, 4, 28 };
			for (int i = 0; i < args.Length; i++)
			{
				int hw = CryptoUtils.HammingWeight(args[i]);
				Trace("{0,10} {0:x8} = {1}", args[i], hw);
				Assert.AreEqual(counts[i], hw);
			}
		}

		[TestMethod]
		public void T060_Random()
		{
			using var crypto = new CryptoUtils();
			byte[] buff = new byte[64];
			crypto.GetRandomBytes(buff);
			Dump("Filled buffer", buff);
			buff = crypto.GetRandomBytes(64);
			Dump("Returned buffer", buff);
			Dump("Random int", crypto.GetRandomInt());
			Dump("Random long", crypto.GetRandomLong());
			Dump("Random Guid", crypto.GetRandomGuid());
			// Draw a bar graph
			buff = crypto.GetRandomBytes(768);
			int[] totals = new int[16];
			foreach (byte b in buff)
			{
				int ix = b & 0x0f;
				totals[ix]++;
				ix = (b & 0xf0) >> 4;
				totals[ix]++;
			}
			for (int i = 0; i < 16; i++)
			{
				Trace("{0,2} {1,3} {2}", i, totals[i], new string('\u25d8', totals[i]));
			}
		}

		[TestMethod]
		public void T070_Crc32()
		{
			var crc = new Crc32();
			var datas = new[,]
			{
				{ "00000000", "" },
				{ "cbf43926", "123456789" },
				{ "352441c2", "abc" },
				{ "414fa339", "The quick brown fox jumps over the lazy dog" },
				{ "293b30ac", "Whenever digital data is stored or interfaced, data corruption might occur." },
				{ "f0388924", "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Phasellus luctus augue in facilisis varius. Duis vel lacinia est. Phasellus vehicula neque sed lorem molestie sollicitudin. Nullam volutpat molestie elementum. Sed sit amet velit id odio eleifend euismod sit amet non lorem." }
			};
			for (int i = 0; i < datas.GetLength(0); i++)
			{
				crc.Reset();
				crc.Update(GetBytes(datas[i, 1]));
				string showval = $"{crc.Value:x8}";
				Trace("{0,10} | {0:x8} | {1}", crc.Value, datas[i, 1]);
				Assert.AreEqual(datas[i, 0], showval);
			}

			uint h = crc.ComputeChecksum(GetBytes("0123456789"));
			Trace($"ComputeChecksum -> {h:X8}");
			crc.Reset();
			crc.Update(GetBytes("0123"));
			crc.Update(GetBytes("456789"));
			Trace($"Two updates -> {crc.Value:X8}");
			Assert.AreEqual(h, crc.Value);
		}

		/// <summary>
		/// CRC64 ECMA test vector results obtained from http://www.nitrxgen.net/hashgen/
		/// </summary>
		[TestMethod]
		public void T080_Crc64()
		{
			var crc = new Crc64();
			Calc64(crc, "", 0x0000000000000000);
			crc.Reset();
			Calc64(crc, "1", 0x724B8ECDD64D0D5A);
			crc.Reset();
			Calc64(crc, "abc", 0x048B813AF9F49702);
			crc.Reset();
			Calc64(crc, "123456789", 0x62EC59E3F1A4F00A);
			crc.Reset();
			Calc64(crc, "The quick brown fox jumps over the lazy dog", 0xBCD8BB366D256116);
			crc.Reset();
			Calc64(crc, "abcdefghijklmnopqrstuvwxyz", 0x59F079F9218BAAA1);

			ulong h = crc.ComputeChecksum(GetBytes("0123456789"));
			Trace($"ComputeChecksum -> {h:X16}");
			crc.Reset();
			crc.Update(GetBytes("0123"));
			crc.Update(GetBytes("456789"));
			Trace($"Two updates -> {crc.Value:X16}");
			Assert.AreEqual(h, crc.Value);
		}

		[TestMethod]
		public void T090_Crc32_Stream()
		{
			var data = new byte[128 * 1024];
			var crc = new Crc32();
			uint hash1 = crc.ComputeChecksum(data);
			Trace("hash1 = {0:x8} {0}", hash1);
			using var ms = new MemoryStream(data);
			uint hash2 = crc.ComputeChecksum(ms);
			Trace("hash2 = {0:x8} {0}", hash2);
			Assert.AreEqual(hash1, hash2);
		}

		[TestMethod]
		public void T100_Crc64_Stream()
		{
			var data = new byte[128 * 1024];
			var crc = new Crc64();
			ulong hash1 = crc.ComputeChecksum(data);
			Trace("hash1 = {0:x16} {0}", hash1);
			using var ms = new MemoryStream(data);
			ulong hash2 = crc.ComputeChecksum(ms);
			Trace("hash2 = {0:x16} {0}", hash2);
			Assert.AreEqual(hash1, hash2);
		}

		[TestMethod]
		public void T110_CRC32_Collide()
		{
			var crc32 = new Crc32();
			// See: http://programmers.stackexchange.com/questions/49550/which-hashing-algorithm-is-best-for-uniqueness-and-speed
			uint h1 = crc32.ComputeChecksum(Encoding.ASCII.GetBytes("codding"));
			uint h2 = crc32.ComputeChecksum(Encoding.ASCII.GetBytes("gnu"));
			Trace("'codding' {0:x8} == 'gnu' {1:x8}", h1, h2);
			Assert.AreEqual(h1, h2);
		}

		readonly byte[] SimpleIV = new byte[] { 0x5c, 0x5c, 0x5c, 0x5c, 0x5c };
		readonly byte[] SimpleKey = new byte[] { 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa };
		const string SimplePlainText = "Tell General Café to attack at dawn!";

		[TestMethod]
		public void T120_SimpleEncryption()
		{
			using var crypto = new CryptoUtils();
			byte[] plainBuff = Encoding.UTF8.GetBytes(SimplePlainText);
			byte[] scramBuff = crypto.Encrypt(plainBuff, SimpleIV, SimpleKey);
			Trace("Plain text ........... {0}", SimplePlainText);
			Trace("Plain buffer ......... {0}", ToHexChars(plainBuff));
			Trace("IV ................... {0}", ToHexChars(SimpleIV));
			Trace("Key .................. {0}", ToHexChars(SimpleKey));
			Trace("Encrypted buffer ..... {0}", ToHexChars(scramBuff));
			Trace("Password ............. {0}", Password);
			byte[] decryptbuff = crypto.Decrypt(scramBuff, SimpleIV, SimpleKey);
			Trace("Decrypted buffer ..... {0}", ToHexChars(decryptbuff));
			Assert.AreEqual(Convert.ToBase64String(plainBuff), Convert.ToBase64String(decryptbuff));
			scramBuff = crypto.Encrypt(plainBuff, Password);
			Trace("Encrypted buffer ..... {0}", ToHexChars(scramBuff));
			string scram64 = crypto.Encrypt(SimplePlainText, Password);
			Trace("Encrypted string ..... {0}", scram64);
		}

		void Calc64(Crc64 crc, string s, ulong expected)
		{
			byte[] buff = Encoding.ASCII.GetBytes(s);
			crc.Update(buff);
			Trace("CRC64 {0,16:X16} <-- '{1}' • {2}", crc.Value, s, ToHexChars(buff));
			Trace("      {0,16:X16}", expected);
		}

		void Dump(string title, object value)
		{
			string s = value.ToString();
			if (value is byte[] v)
			{
				s = BitConverter.ToString(v).Replace("-", "");
				if (s.Length > DumpMaxlen)
				{
					s = string.Format("{0}...{1}", s.Substring(0, (DumpMaxlen / 2)), s.Substring(s.Length - (DumpMaxlen / 2), DumpMaxlen / 2));
				}
				s = string.Format("<{0:0000}>{1}", v.Length, s);
			}
			if (value is int i)
			{
				s = string.Format("0x{0:x8} {0}", i);
			}
			if (value is long l)
			{
				s = string.Format("0x{0:x16} {0}", l);
			}
			Trace("\u25a0 {0}\n  {1}", title, s);
		}

		static string ToHexChars(byte[] buffer) => BitConverter.ToString(buffer).Replace("-", "");

		static byte[] GetBytes(string s) => Encoding.UTF8.GetBytes(s);
	}
}
