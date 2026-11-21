using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.Native;

namespace Orthogonal.Common.Basic.UnitTests;

[TestClass]
public class NativeTests : FixtureBase
{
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
}
