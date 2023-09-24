using System;
using System.ComponentModel;
using System.IO;
using System.Linq;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	[DisplayName("Visual Studio Solution Properties")]
	public sealed class SolutionData
	{
		public SolutionData(FileInfo file, string? format, string? version, string? minVersion, string? vsVersion, SolProject[] projectRefs)
		{
			File = file;
			Format = format;
			Version = version;
			MinVersion = minVersion;
			VsVersion = vsVersion;
			ProjectRefs = projectRefs;
		}

		[Browsable(false)]
		public FileInfo File { get; }

		[Category("Data")]
		public string? Format { get; }

		[Category("Data")]
		public string? Version { get; }

		[DisplayName("Minimum Version")]
		[Category("Data")]
		public string? MinVersion { get; }

		[DisplayName("Visual Studio Version")]
		[Category("Data")]
		public string? VsVersion { get; }

		[Browsable(false)]
		public SolProject[] ProjectRefs { get; }

		[Browsable(false)]
		public int Sid { get; } = Guid.NewGuid().GetHashCode();

		[Browsable(false)]
		public int SdkCount => ProjectRefs.Count(r => r.ProjectLink?.Sdk != null);

		[DisplayName("File Name")]
		[Category("File")]
		public string FullName => File.FullName;

		[DisplayName("Created UTC")]
		[Category("File")]
		public DateTime CreatedUTC => File.CreationTimeUtc;

		[DisplayName("Modified UTC")]
		[Category("File")]
		public DateTime ModifiedUTC => File.LastWriteTimeUtc;

		[DisplayName("File Bytes")]
		[Category("File")]
		public long Length => File.Length;

		public override string ToString() => $"SolutionData({Sid:X8},{File.FullName},{ProjectRefs?.Length})";
	}
}
