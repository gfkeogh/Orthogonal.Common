using System;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class OtherTests : FixtureBase
	{
		[TestMethod]
		public void SimpleParsing()
		{
			SimpleParse result = SimpleParse.Parse("This is first", "TheSecond", "/a", "/+b", "b1", "/c", "c1", "c2", "c3", "/b", "/?", "/c", "C4", "C5");
			Assert.IsFalse(result.IsEmpty);
			Assert.IsFalse(result.IsHelp);
			Assert.AreEqual(2, result.PositionalCount);
			Assert.AreEqual("This is first", result.GetPositional(0));
			Assert.AreEqual("TheSecond", result.GetPositional(1));
			Assert.IsNull(result.GetPositional(2));
			Assert.AreEqual(4, result.SwitchCount);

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

			Assert.IsTrue(result.HasSwitch("c"));
			ss = result.GetSwitchValues("c");
			Assert.AreEqual(5, ss.Length);
			Assert.AreEqual("C4", result.GetSwitchValue("c", 3));
			Assert.AreEqual("c1", result.GetSwitch("c"));

			Assert.IsFalse(result.HasSwitch("d"));

			result = SimpleParse.Parse(Array.Empty<string>());
			Assert.IsTrue(result.IsEmpty);
			Assert.IsFalse(result.IsHelp);

			result = SimpleParse.Parse("/?");
			Assert.IsFalse(result.IsEmpty);
			Assert.IsTrue(result.IsHelp);
		}

		[TestMethod]
		public void Damm_Checksums()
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
				string number = new string(Enumerable.Range(0, len).Select(n => (rand.Next() % 10).ToString()[0]).ToArray());
				int check = Damm.CalculateCheckSum(number);
				string checksum = Damm.GenerateCheckSum(number);
				Trace($"{check} {number} -> {checksum}");
				Assert.IsTrue(Damm.ValidateCheckSum(checksum));
			}
		}

		[TestMethod]
		public void Verhoeff_Checksums()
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
				string number = new string(Enumerable.Range(0, len).Select(n => (rand.Next() % 10).ToString()[0]).ToArray());
				int check = Verhoeff.CalculateCheckSum(number);
				string checksum = Verhoeff.GenerateCheckSum(number);
				Trace($"{check} {number} -> {checksum}");
				Assert.IsTrue(Verhoeff.ValidateCheckSum(checksum));
			}
		}

#if !NETCOREAPP
		[TestMethod]
		public void Native_Tests()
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
		[Ignore]
		public void VSProject_Scanner()
		{
			var query = VSProjectScanner.Scan(@"K:\dev\Libraries", BinaryInspectType.FileVersionInfo | BinaryInspectType.AssemblyLoad, new string[] { @"\bin", @"\obj", "packages" });
			var items = query.ToArray();
			foreach (var item in items)
			{
				Trace($"{item.ProjectFile}");
			}
		}
	}
}
