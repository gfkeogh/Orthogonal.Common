using System;
using System.Collections.Generic;
using System.IO;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Project data returned by the <see cref="SolutionScanner"/> class.
	/// </summary>
	public sealed class Project : IComparable<Project>, IEquatable<Project>
	{
		public string Name { get; set; }
		public string Sdk { get; set; }
		public string RelPath { get; set; }
		public string Error { get; set; }
		public bool HasImport { get; set; }
		public string Company { get; set; }
		public string Product { get; set; }
		public string Copyright { get; set; }
		public string Trademark { get; set; }
		public string Description { get; set; }
		public Solution Solution { get; set; }
		public IDictionary<string, string> Properties { get; set; }
		public string PlainName => Path.GetFileNameWithoutExtension(RelPath);
		public string FullFilename => Path.Combine(Solution.DirectoryName, RelPath);
		public string FullDirname => Path.GetDirectoryName(FullFilename);
		public string[] TargetFrameworks { get; set; }
		public string Version { get; set; }
		public Reference[] References { get; set; }
		public int CompareTo(Project other) => string.Compare(PlainName, other.PlainName, true);
		public bool Equals(Project other) => CompareTo(other) == 0;
		public override string ToString() => $"({Name},{RelPath},#{References?.Length},{Sdk},{TargetFrameworks?.Length})";
		public override int GetHashCode() => PlainName.ToUpper().GetHashCode();
	}
}
