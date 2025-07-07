using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests;

[TestClass]
public class OtherTests : FixtureBase
{
	[TestMethod]
	public void T010_SimpleParsing()
	{
		SimpleParse result = SimpleParse.Parse("This is first", "TheSecond", "/a", "/+b", "b1", "/c", "c1", "c2", "c3", "/b", "/?", "/c", "C4", "C5", "/+s", "/-t", "/+z", "zone", "ztwo");
		Assert.IsFalse(result.IsEmpty);
		Assert.IsFalse(result.IsHelp);
		Assert.AreEqual(2, result.PositionalCount);
		Assert.AreEqual("This is first", result.GetPositional(0));
		Assert.AreEqual("TheSecond", result.GetPositional(1));
		Assert.IsNull(result.GetPositional(2));
		Assert.AreEqual(7, result.SwitchCount);

		Assert.IsTrue(result.HasSwitch("a"));
		Assert.IsNull(result.GetSwitch("a"));
		string[] ss = result.GetSwitchValues("a");
		Assert.AreEqual(0, ss.Length);

		Assert.IsTrue(result.HasSwitch("b"));
		Assert.AreEqual("b1", result.GetSwitch("b"));
		Assert.AreEqual("b1", result.GetSwitchValue("b", 0));
		Assert.IsNull(result.GetSwitchValue("b", 1));
		ss = result.GetSwitchValues("b");
		Assert.AreEqual(1, ss.Length);
		Assert.AreEqual("b1", ss[0]);

		Assert.IsTrue(result.HasSwitch("c"));
		ss = result.GetSwitchValues("c");
		Assert.AreEqual(5, ss.Length);
		Assert.AreEqual("C4", result.GetSwitchValue("c", 3));
		Assert.AreEqual("c1", result.GetSwitch("c"));

		Assert.IsFalse(result.HasSwitch("d"));

		Assert.IsTrue(result.HasSwitch("s"));
		Assert.IsTrue(result.HasSwitchOn("s"));
		Assert.IsFalse(result.HasSwitchOff("s"));

		Assert.IsTrue(result.HasSwitch("t"));
		Assert.IsTrue(result.HasSwitchOff("t"));
		Assert.IsFalse(result.HasSwitchOn("t"));

		Assert.IsTrue(result.HasSwitch("z"));
		Assert.IsTrue(result.HasSwitchOn("z"));
		Assert.IsFalse(result.HasSwitchOff("z"));
		Assert.AreEqual("zone", result.GetSwitch("z"));
		Assert.AreEqual("zone", result.GetSwitchValue("z", 0));
		Assert.AreEqual("ztwo", result.GetSwitchValue("z", 1));
		Assert.IsNull(result.GetSwitchValue("z", 2));
		ss = result.GetSwitchValues("z");
		Assert.AreEqual(2, ss.Length);
		Assert.AreEqual("zone", ss[0]);
		Assert.AreEqual("ztwo", ss[1]);

		Assert.IsFalse(result.HasSwitchOn("xx"));
		Assert.IsFalse(result.HasSwitchOff("xx"));

		result = SimpleParse.Parse([]);
		Assert.IsTrue(result.IsEmpty);
		Assert.IsFalse(result.IsHelp);

		result = SimpleParse.Parse("/?");
		Assert.IsFalse(result.IsEmpty);
		Assert.IsTrue(result.IsHelp);
	}

	[TestMethod]
	public void T020_Damm_Checksums()
	{
		Assert.AreEqual(4, Damm.CalculateCheckSum("572"));
		Assert.AreEqual("5724", Damm.GenerateCheckSum("572"));
		Trace($"(blank) -> " + Damm.GenerateCheckSum(""));
		Trace($"0 -> " + Damm.GenerateCheckSum("0"));
		Trace($"01 -> " + Damm.GenerateCheckSum("01"));
		Trace($"001 -> " + Damm.GenerateCheckSum("001"));
		Trace($"1 -> " + Damm.GenerateCheckSum("1"));
		Trace($"10 -> " + Damm.GenerateCheckSum("10"));
		Trace($"100 -> " + Damm.GenerateCheckSum("100"));
		Assert.AreEqual("0", Damm.GenerateCheckSum(""));
		Assert.AreEqual("00", Damm.GenerateCheckSum("0"));
		Assert.AreEqual("013", Damm.GenerateCheckSum("01"));
		Assert.AreEqual("0013", Damm.GenerateCheckSum("001"));
		Assert.AreEqual("13", Damm.GenerateCheckSum("1"));
		Assert.AreEqual("101", Damm.GenerateCheckSum("10"));
		Assert.AreEqual("1007", Damm.GenerateCheckSum("100"));
		var rand = new Random();
		for (int i = 0; i < 10; i++)
		{
			int len = rand.Next(1, 20);
			string number = new([.. Enumerable.Range(0, len).Select(n => (rand.Next() % 10).ToString()[0])]);
			int check = Damm.CalculateCheckSum(number);
			string checksum = Damm.GenerateCheckSum(number);
			Trace($"{check} {number} -> {checksum}");
			Assert.IsTrue(Damm.ValidateCheckSum(checksum));
		}
	}

	[TestMethod]
	public void T030_Verhoeff_Checksums()
	{
		Trace($"(blank) -> " + Verhoeff.GenerateCheckSum(""));
		Trace($"0 -> " + Verhoeff.GenerateCheckSum("0"));
		Trace($"01 -> " + Verhoeff.GenerateCheckSum("01"));
		Trace($"001 -> " + Verhoeff.GenerateCheckSum("001"));
		Trace($"1 -> " + Verhoeff.GenerateCheckSum("1"));
		Trace($"10 -> " + Verhoeff.GenerateCheckSum("10"));
		Trace($"100 -> " + Verhoeff.GenerateCheckSum("100"));
		Assert.AreEqual("0", Verhoeff.GenerateCheckSum(""));
		Assert.AreEqual("04", Verhoeff.GenerateCheckSum("0"));
		Assert.AreEqual("010", Verhoeff.GenerateCheckSum("01"));
		Assert.AreEqual("0018", Verhoeff.GenerateCheckSum("001"));
		Assert.AreEqual("15", Verhoeff.GenerateCheckSum("1"));
		Assert.AreEqual("109", Verhoeff.GenerateCheckSum("10"));
		Assert.AreEqual("1003", Verhoeff.GenerateCheckSum("100"));
		var rand = new Random();
		for (int i = 0; i < 10; i++)
		{
			int len = rand.Next(1, 30);
			string number = new([.. Enumerable.Range(0, len).Select(n => (rand.Next() % 10).ToString()[0])]);
			int check = Verhoeff.CalculateCheckSum(number);
			string checksum = Verhoeff.GenerateCheckSum(number);
			Trace($"{check} {number} -> {checksum}");
			Assert.IsTrue(Verhoeff.ValidateCheckSum(checksum));
		}
	}

#if NETFRAMEWORK
	[TestMethod]
	public void T040_Native_Tests()
	{
		var names = new string[]
		{
			@"X:\temp\mock.exe",
			"another.pdf",
			"readme.txt",
			"library.dll",
			"unknown.blah"
		};
		foreach (string name in names)
		{
			using (var info = NativeUtils.GetShellFileInfo(name))
			{
				Trace(name);
				Trace($"- TypeName = {info.TypeName}");
				Trace($"- SmallIcon {info.SmallIcon?.Width} \xd7 {info.SmallIcon?.Height}");
				Trace($"- LargeIcon {info.LargeIcon?.Width} \xd7 {info.LargeIcon?.Height}");
				info.Dispose();
			}
		}
		var rand = new Random();
		for (int i = 1; i <= 15; i++)
		{
			long n = (long)(rand.NextDouble() * Math.Pow(10, i));
			string s = NativeUtils.ToShellSize(n);
			Trace($"{n,10} -> {s}");
		}
	}
#endif

	[TestMethod]
	public void T060_Nice_Buffer()
	{
		for (int i = 12; i <= 20; i++)
		{
			var buff = new byte[i];
			Trace(buff.Sample(4));
		}
		for (int i = 66; i <= 76; i++)
		{
			var buff = new byte[i];
			Trace(buff.Sample());
		}
	}

	[TestMethod]
	public void T070_Nice_String()
	{
		for (int i = 1; i <= 26; i++)
		{
			string value = new([.. Enumerable.Range(0, i).Select(x => (char)(x + 65))]);
			Trace(value.Sample(4));
		}
		const string Lorem = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. In sed augue quis diam lobortis laoreet id a enim. Phasellus vitae vulputate ex. Morbi elementum, erat non pulvinar molestie, est dolor semper massa, quis dapibus quam lacus ut metus. Proin convallis, tortor imperdiet iaculis hendrerit, lacus lacus hendrerit neque.";
		for (int i = 75; i <= 100; i++)
		{
			string value = Lorem[..i];
			string sample = value.Sample();
			Trace($"{sample.Length:D3} | {sample}");
		}
	}

	[TestMethod]
	public void T070_Nice_Bits()
	{
		Assert.AreEqual("00000000-00000000-00000000-00000000", 0.Bits());
		Assert.AreEqual("10000000-00000000-00000000-00000000", int.MinValue.Bits());
		Assert.AreEqual("01111111-11111111-11111111-11111111", int.MaxValue.Bits());
		Assert.AreEqual("00000000-00000000-00000000-00000000", uint.MinValue.Bits());
		Assert.AreEqual("11111111-11111111-11111111-11111111", uint.MaxValue.Bits());
		Assert.AreEqual("00000000-00000000-00000000-00000000-00000000-00000000-00000000-00000000", 0L.Bits());
		Assert.AreEqual("10000000-00000000-00000000-00000000-00000000-00000000-00000000-00000000", long.MinValue.Bits());
		Assert.AreEqual("01111111-11111111-11111111-11111111-11111111-11111111-11111111-11111111", long.MaxValue.Bits());
		Assert.AreEqual("00000000-00000000-00000000-00000000-00000000-00000000-00000000-00000000", ulong.MinValue.Bits());
		Assert.AreEqual("11111111-11111111-11111111-11111111-11111111-11111111-11111111-11111111", ulong.MaxValue.Bits());
	}

	[TestMethod]
	public void T080_Tablize()
	{
		string[] lines = File.ReadAllLines(@"data\random-table.tsv");
		Trace("Nice TSV");
		foreach (string line in NiceFormatter.TablizeTsv(lines, 50)) Trace(line);
		Trace("Nice Objects");
		var list = new List<MockItem>();
		static string? Reduce(string? s) => string.IsNullOrEmpty(s) ? null : s;
		foreach (string line in lines.Skip(1))
		{
			string[] tokens = line.Split("\t");
			var row = new MockItem(int.Parse(tokens[0]),
				tokens[1],
				tokens[2],
				Reduce(tokens[3]),
				Reduce(tokens[4]),
				Reduce(tokens[5]),
				Reduce(tokens[6])
			);
			list.Add(row);
		}
		foreach (string line in NiceFormatter.Tablize(list, 50)) Trace(line);
	}

	[TestMethod]
	public void T100_RC4()
	{
		// See: https://www.rfc-editor.org/rfc/rfc6229
		byte[] buff = [.. RC4Utility.Keystream([1, 2, 3, 4, 5, 6, 7, 8]).Take(32)];
		Assert.AreEqual(0x97, buff[0]);
		Assert.AreEqual(0x09, buff[31]);
		buff = [.. RC4Utility.Keystream(FromHex("1ada31d5cf688221c109163908ebe51debb46227c6cc8b37641910833222772a")).Take(32)];
		Assert.AreEqual(0xdd, buff[0]);
		Assert.AreEqual(0xeb, buff[31]);
	}

	[TestMethod]
	public void T200_HexDump()
	{
		byte[] data = File.ReadAllBytes(@"K:\dev_rcs\redcentre.snk");
		foreach (string line in NiceFormatter.PrintBuffer(data, 6)) Trace(line);
	}

#nullable enable

	public sealed record MockItem(int Id, string FirstName, string LastName, string? Email, string? Company, string? Animal, string? Comment);
}
