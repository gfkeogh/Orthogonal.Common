using System;
using System.IO;
using System.Linq;

namespace Orthogonal.Common.Basic.DepScan
{
	public enum ProjectLanguage
	{
		CSharp,
		VisualBasic,
		FSharp
	}

	public class ProjectData
	{
		public ProjectData(long projectId, Guid type, ProjectLanguage language, string name, string relativePath, FileInfo file)
		{
			Id = projectId;
			Type = type;
			Language = language;
			Name = name;
			RelativePath = relativePath;
			File = file;
		}

		public long Id { get; }
		public Guid Type { get; }
		public ProjectLanguage Language { get; }
		public string Name { get; }
		public string RelativePath { get; }
		public string Sdk { get; set; }
		public Version Version { get; set; }
		public string InformationalVersion { get; set; }
		public string Company { get; set; }
		public string OutputType { get; set; }
		public string Description { get; set; }
		public string Authors { get; set; }
		public string Product { get; set; }
		public string Title { get; set; }
		public string Copyright { get; set; }
		public string Trademark { get; set; }
		public string PackageReleaseNotes { get; set; }
		public bool SignAssembly { get; set; }
		public bool HasWPF { get; set; }
		public bool HasWinForms { get; set; }
		public bool HasLog4net { get; set; }
		public bool HasMvvmToolkit { get; set; }
		public string AssemblyOriginatorKeyFile { get; set; }
		public string AssemblyName { get; set; }
		public string PostBuildEvent { get; set; }
		public byte[] Modulus { get; set; }
		public string DisplayModulus => Modulus == null ? null : string.Join("", Modulus.Select(b => b.ToString("X2")));
		public string[] TFMs { get; set; }
		public string[] Configurations { get; set; }
		public FileInfo File { get; }
		public long[] ReferenceIds { get; set; } = Array.Empty<long>();
		public long[] ProjRefIds { get; set; } = Array.Empty<long>();
		public string SortKey => File?.FullName.ToUpperInvariant() ?? Name.ToUpperInvariant();

		public override string ToString() => $"ProjectData({Id:X16},{Name},{File?.FullName})";
	}
}
