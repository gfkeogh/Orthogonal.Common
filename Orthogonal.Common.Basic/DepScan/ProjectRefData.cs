using System.IO;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	public class ProjectRefData
	{
		public ProjectRefData(long id, string? name, string include)
		{
			Id = id;
			Name = name;
			Include = include;
		}

		public long Id { get; }
		public string? Name { get; }
		public string Include { get; }
		public FileInfo? IncFile { get; set; }
		public string? Sdk { get; set; }

		public string DisplayName => IncFile != null ? Path.GetFileNameWithoutExtension(IncFile.Name) : Name ?? Include;

		public override string ToString() => $"ProjectRefData({Id:X16},{Name},{Sdk},{IncFile?.FullName})";
	}
}
