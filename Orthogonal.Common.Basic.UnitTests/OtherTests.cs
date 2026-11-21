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
		Assert.IsEmpty(ss);

		Assert.IsTrue(result.HasSwitch("b"));
		Assert.AreEqual("b1", result.GetSwitch("b"));
		Assert.AreEqual("b1", result.GetSwitchValue("b", 0));
		Assert.IsNull(result.GetSwitchValue("b", 1));
		ss = result.GetSwitchValues("b");
		Assert.HasCount(1, ss);
		Assert.AreEqual("b1", ss[0]);

		Assert.IsTrue(result.HasSwitch("c"));
		ss = result.GetSwitchValues("c");
		Assert.HasCount(5, ss);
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
		Assert.HasCount(2, ss);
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

	/// <summary>
	/// Displays some sample output of the <see cref="NiceFormatter"/> class for various buffer sizes. Does not assert anything.
	/// </summary>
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
			string value = Lorem.Substring(0,i);
			string sample = value.Sample();
			Trace($"{sample.Length:D3} | {sample}");
		}
	}

	[TestMethod]
	public void T072_Nice_Bits()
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
		string[] lines = File.ReadAllLines(Resolve(@"data\random-table.tsv"));
		Trace("Nice TSV");
		foreach (string line in NiceFormatter.TablizeTsv(lines, 50)) Trace(line);
		Trace("Nice Objects");
		var list = new List<MockItem>();
		static string? Reduce(string? s) => string.IsNullOrEmpty(s) ? null : s;
		foreach (string line in lines.Skip(1))
		{
			string[] tokens = line.Split('\t');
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
	public void T200_HexDump()
	{
		var file = new FileInfo(@"Orthogonal.Common.Basic.pdb");
		byte[] data = File.ReadAllBytes(file.FullName);
		long full = file.Length / 0x20;
		long rem = file.Length % 0x20;
		Trace($"File: {file.FullName}");
		Trace($"Length: {file.Length} (Full blocks: {full}, Remaining: {rem})");
		foreach (string line in NiceFormatter.PrintBuffer(data, 6)) Trace(line);
	}

#nullable enable

	public sealed class MockItem
	{
		public MockItem(int Id, string FirstName, string LastName, string? Email, string? Company, string? Animal, string? Comment)
		{
			this.Id = Id;
			this.FirstName = FirstName;
			this.LastName = LastName;
			this.Email = Email;
			this.Company = Company;
			this.Animal = Animal;
			this.Comment = Comment;
		}

		public int Id { get; }
		public string FirstName { get; }
		public string LastName { get; }
		public string? Email { get; }
		public string? Company { get; }
		public string? Animal { get; }
		public string? Comment { get; }
	}
}
