using System.Collections.Generic;
using System.IO;
using System.Linq;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	public class SolutionData
	{
		public SolutionData(long solutionId, FileInfo file, string? format, string? version, string? minVersion, string? vsVersion, IEnumerable<long> projectIds)
		{
			Id = solutionId;
			File = file;
			Format = format;
			Version = version;
			MinVersion = minVersion;
			VsVersion = vsVersion;
			ProjectIds = projectIds.ToArray();
		}

		public long Id { get; }
		public FileInfo File { get; }
		public string? Format { get; }
		public string? Version { get; }
		public string? MinVersion { get; }
		public string? VsVersion { get; }
		public long[] ProjectIds { get; }

		public override string ToString() => $"SolutionData({Id:X16},{File.FullName})";
	}
}
