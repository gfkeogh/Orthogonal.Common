using System;

namespace Orthogonal.Common.Basic.SolutionScan
{
	/// <summary>
	/// Project and package reference data returned by the <see cref="Scanner"/> class.
	/// </summary>
	public sealed class Reference : IComparable<Reference>, IEquatable<Reference>
	{
		public string Name { get; set; }
		public string Version { get; set; }
		public Project Project { get; set; }
		public bool IsProjectRef { get; set; }
		public string Label => Version == null ? Name : $"{Name} {Version}";
		public bool Equals(Reference other) => Name == other.Name && Version == other.Version;
		public int CompareTo(Reference other) => string.Compare($"{Name}+{Version}", $"{other.Name}+{other.Version}", true);
		public override int GetHashCode() => $"{Name}+{Version}".GetHashCode();
		public override string ToString() => $"({Name},{Version},{IsProjectRef})";
	}
}
