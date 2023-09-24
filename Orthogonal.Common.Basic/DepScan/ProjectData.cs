using System;
using System.ComponentModel;
using System.IO;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	[DisplayName("Visual Studio Project Properties")]
	public sealed class ProjectData
	{
		public ProjectData(FileInfo file, string? sdk = null, Version? version = null, string? infoVer = null, string? outputType = null, string? company = null, string? description = null, string? authors = null, string? product = null, string? title = null, string? copyright = null, string? packReleaseNotes = null, string[]? tfms = null, byte[]? modulus = null)
		{
			File = file;
			Sdk = sdk;
			Version = version;
			InfoVer = infoVer;
			OutputType = outputType;
			Company = company;
			Description = description;
			Authors = authors;
			Product = product;
			Title = title;
			Copyright = copyright;
			PackReleaseNotes = packReleaseNotes;
			Tfms = tfms;
			Modulus = modulus;
		}

		public ProjectData(FileInfo file)
			: this(file, null, null, null, null, null, null, null, null, null) { }

		[Browsable(false)]
		public int Pid { get; } = Guid.NewGuid().GetHashCode();

		[Browsable(false)]
		public ReferenceData[]? Refs { get; set; }

		[Browsable(false)]
		public bool HasRefs => Refs?.Length > 0;

		[Category("Data")]
		[DisplayName("TFM(s)")]
		public string? ShowTfms => Tfms == null ? null : string.Join(";", Tfms);

		[Browsable(false)]
		public FileInfo File { get; }

		[Category("Data")]
		[DisplayName("SDK")]
		public string? Sdk { get; }

		[Category("Data")]
		public Version? Version { get; }

		[Category("Data")]
		[DisplayName("Build Note")]
		public string? InfoVer { get; }

		[Category("Data")]
		[DisplayName("Output Type")]
		public string? OutputType { get; }

		[Category("Data")]
		public string? Company { get; }

		[Category("Data")]
		public string? Description { get; }

		[Category("Data")]
		public string? Authors { get; }

		[Category("Data")]
		public string? Product { get; }

		[Category("Data")]
		public string? Title { get; }

		[Category("Data")]
		public string? Copyright { get; }

		[Category("Data")]
		[DisplayName("Package Release Notes")]
		public string? PackReleaseNotes { get; }

		[Browsable(false)]
		public string[]? Tfms { get; }

		[Browsable(false)]
		public byte[]? Modulus { get; }

		[DisplayName("File Name")]
		[Category("File")]
		public string? FullName => File?.FullName;

		[DisplayName("Created UTC")]
		[Category("File")]
		public DateTime? CreatedUTC => File?.CreationTimeUtc;

		[DisplayName("Modified UTC")]
		[Category("File")]
		public DateTime? ModifiedUTC => File?.LastWriteTimeUtc;

		[DisplayName("File Bytes")]
		[Category("File")]
		public long? Length => File?.Length;

		public override string ToString() => $"ProjectData({Pid:X8},{File.FullName},{Refs?.Length})";
	}
}
