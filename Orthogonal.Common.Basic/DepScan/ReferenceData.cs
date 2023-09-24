using System;
using System.ComponentModel;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	[DisplayName("Visual Studio Package or Reference Properties")]
	public sealed class ReferenceData
	{
		public ReferenceData(string packageName, Version version, bool isProjectRef, int depth)
		{
			PackageName = packageName;
			Version = version;
			IsProjectRef = isProjectRef;
			Depth = depth;
		}

		[Browsable(false)]
		public int Rid { get; } = Guid.NewGuid().GetHashCode();

		[Browsable(false)]
		public ReferenceData[]? Children { get; set; }

		[DisplayName("Has Children")]
		[Category("Data")]
		public bool HasChildren => Children?.Length > 0;

		[DisplayName("Error Message")]
		[Category("Data")]
		public string? Message { get; set; }

		[Category("Data")]
		public string Key => $"{PackageName} {Version}";

		[Category("Data")]
		public string PackageName { get; }

		[Category("Data")]
		public Version Version { get; }

		[Category("Data")]
		public bool IsProjectRef { get; }

		[Browsable(false)]
		public int Depth { get; }

		public override string ToString() => $"({Rid:X8},{PackageName},{Version},{IsProjectRef})";
	}
}