using Microsoft.VisualStudio.TestTools.UnitTesting;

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
		// Pending creation of a new test.
	}
}
