using System;

namespace Orthogonal.Common.Basic.DepScan
{
	public sealed class ScanResult
	{
		public ScanResult(SolutionData[] solutions, ProjectData[] projects, ReferenceData[] references, TimeSpan elapsed)
		{
			Solutions = solutions;
			Projects = projects;
			References = references;
			Elapsed = elapsed;
		}

		public bool HasResults => Solutions.Length > 0 || Projects.Length > 0;

		public SolutionData[] Solutions { get; }
		public ProjectData[] Projects { get; }
		public ReferenceData[] References { get; }
		public TimeSpan Elapsed { get; }
	}
}