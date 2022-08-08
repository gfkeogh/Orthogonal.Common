using System;
using System.Collections.Generic;
using System.IO;

namespace Orthogonal.Common.Basic.SolutionScan
{
	/// <summary>
	/// Project data returned by the <see cref="Scanner"/> class.
	/// </summary>
	public sealed class Project : IComparable<Project>, IEquatable<Project>
	{
		public string Name { get; set; }
		public string Sdk { get; set; }
		public string RelPath { get; set; }
		public string FullRelPath { get; set; }
		public string AssemblyName { get; set; }
		public string[] TargetFrameworks { get; set; }
		public string Version { get; set; }
		public string FileVersion { get; set; }
		public string InfoVersion { get; set; }
		public bool HasImport { get; set; }
		public bool? HasWPF { get; set; }
		public bool? HasWinForms { get; set; }
		public bool? HasAspNet { get; set; }
		public bool? HasMSTest { get; set; }
		public bool? HasLog4net { get; set; }
		public string OutputType { get; set; }
		public string Title { get; set; }
		public string Company { get; set; }
		public string Product { get; set; }
		public string Copyright { get; set; }
		public string Trademark { get; set; }
		public string Description { get; set; }
		public string ProcessorArchitecture { get; set; }
		public string Culture { get; set; }
		public byte[] PublicKeyToken { get; set; }
		public string Error { get; set; }
		public Solution Solution { get; set; }
		public IDictionary<string, string> Properties { get; set; }
		public string PlainName => Path.GetFileNameWithoutExtension(RelPath);
		public string FullDirname => Path.GetDirectoryName(FullRelPath);
		public Reference[] References { get; set; }
		public int CompareTo(Project other) => string.Compare(PlainName, other.PlainName, true);
		public bool Equals(Project other) => CompareTo(other) == 0;
		public override string ToString() => $"({Name},{RelPath},#{References?.Length},{Sdk},{TargetFrameworks?.Length})";
		public override int GetHashCode() => PlainName.ToUpper().GetHashCode();
	}
}
