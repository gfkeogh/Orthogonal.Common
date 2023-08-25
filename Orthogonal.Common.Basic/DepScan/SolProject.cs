#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	public sealed class SolProject
	{
		public SolProject(string name, string relPath, string fullName)
		{
			Name = name;
			RelPath = relPath;
			FullName = fullName;
		}

		public string Name { get; }
		public string RelPath { get; }
		public string FullName { get; }
		public ProjectData? ProjectLink { get; set; }

		public override string ToString() => $"SolProject({ProjectLink})";
	}
}
