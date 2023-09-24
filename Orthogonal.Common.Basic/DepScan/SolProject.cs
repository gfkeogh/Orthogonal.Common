#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	/// <summary>
	/// Represents the reference to a project inside a solution file. The simple properties contain the
	/// values parsed out of the reference element. If the referenced project exists, then it is parsed
	/// and the <see cref="ProjectLink"/> property is set (a null indicates the project file was not found
	/// or it was inaccessible).
	/// </summary>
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
