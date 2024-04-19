using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.DepScan;

namespace Orthogonal.Common.Basic.UnitTests;

[TestClass]
public class DepScanTests : FixtureBase
{
	/// <summary>
	/// Point this test to a folder containing lots of Visual Studio solutions as a stress test.
	/// The output files contain dumps of the results as text trees, which might be quite large.
	/// It's a good way of sanity checking the relationship graphs between the solutions,
	/// projects and references.
	/// </summary>
	[TestMethod]
	[Ignore("Nancy Street specific test")]
	public void T010_Scan_Dump()
	{
		var scanner = new DepScanner(@"K:\dev_rcs\Carbon\");	// <========= POINT TO A FOLDER CONTAINING VS SOLUTIONS =========
		var progress = new Progress<string>((s) =>
		{
			Trace($"Scan -> {s}");
		});
		var result = scanner.Scan(null, progress);
		PrintResult(result);
	}

	static void PrintResult(ScanResult result)
	{
		string filename = Path.Combine(Path.GetTempPath(), @"T:\temp\depscan-solutions.txt");
		using (var writer = new StreamWriter(filename))
		{
			foreach (var sol in result.Solutions.OrderBy(s => s.File.FullName.ToUpperInvariant()))
			{
				writer.WriteLine($"{sol.Sid:X8} {sol.File.FullName}");
				foreach (var projref in sol.ProjectRefs.OrderBy(p => p.Name.ToUpperInvariant()))
				{
					if (projref.ProjectLink != null)
					{
						writer.WriteLine($"|  {projref.ProjectLink.Pid:X8} {projref.ProjectLink.Sdk ?? "(.NET)"} {projref.ProjectLink.ShowTfms} {projref.ProjectLink.File.FullName}");
						if (projref.ProjectLink?.Refs?.Length > 0)
						{
							PrintPackrefs(projref.ProjectLink.Refs, 2, writer);
						}
					}
					else
					{
						writer.WriteLine($"|  NO PROJECT {projref.FullName}");
					}
				}
			}
		}
		filename = Path.Combine(Path.GetTempPath(), "depscan-refs.txt");
		using (var writer = new StreamWriter(filename))
		{
			foreach (var pref in result.References)
			{
				writer.WriteLine($"{pref.Rid:X8} {pref.Key}");
				PrintPackrefs(pref.Children!, 1, writer);
			}
		}
	}

	static void PrintPackrefs(ReferenceData[] refs, int depth, StreamWriter writer)
	{
		if (refs == null) return;
		string pfx = string.Join("", Enumerable.Repeat("|  ", depth));
		foreach (var packref in refs.OrderBy(x => x.PackageName.ToUpperInvariant()))
		{
			writer.WriteLine($"{pfx}{packref.Depth} {packref.Rid:X8} {packref.Key} {(packref.IsProjectRef ? "\u25a0" : "")}");
			if (packref.HasChildren)
			{
				PrintPackrefs(packref.Children!, depth + 1, writer);
			}
		}
	}
}
