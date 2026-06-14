using System;
using System.IO;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	public class ReferenceData
	{
		public ReferenceData(long id, string name, Version? version, string? culture, long? publicKeyToken, string? processorArchitecture, bool isPackage)
		{
			Id = id;
			Name = name;
			Version = version;
			Culture = culture;
			PublicKeyToken = publicKeyToken;
			ProcessorArchitecture = processorArchitecture;
			IsPackage = isPackage;
		}

		public long Id { get; }
		public string Name { get; }
		public Version? Version { get; }
		public string? Culture { get; }
		public long? PublicKeyToken { get; }
		public string? ProcessorArchitecture { get; }
		public string? HintPath { get; set; }
		public FileInfo? HintFile { get; set; }
		public bool IsPackage { get; set; }

		public string DisplayName
		{
			get
			{
				if (Version == null) return Name;
				if (Version.Build <= 0 && Version.Revision <= 0) return $"{Name} {Version.Major}.{Version.Minor}";
				if (Version.Revision <= 0) return $"{Name} {Version.Major}.{Version.Minor}.{Version.Build}";
				return $"{Name} {Version}";
			}
		}

		public override string ToString() => $"ReferenceData({Id},{Name},{Version},,{Culture},{PublicKeyToken},{ProcessorArchitecture},{IsPackage},{HintFile?.FullName})";
	}
}
