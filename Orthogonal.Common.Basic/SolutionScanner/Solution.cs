using System.Collections.Generic;
using System.IO;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Solution data returned by the <see cref="SolutionScanner"/> class.
	/// </summary>
	public sealed class Solution
	{
		public string Filename { get; set; }
		public string DirectoryName => Path.GetDirectoryName(Filename);
		public string PlainName => Path.GetFileNameWithoutExtension(Filename);
		public string Format { get; set; }
		public string Version { get; set; }
		public List<Project> Projects { get; set; } = new List<Project>();
		public override string ToString() => $"({Filename},{Format},#{Projects.Count})";
	}
}
