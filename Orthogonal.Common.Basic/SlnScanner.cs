using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Utility class to scan for Visual Studio solutions and parse the child nest of projects and references.
	/// The results can be used to generate miscellaneous cross-reference reports.
	/// </summary>
	public static class SlnScanner
	{
		/// <summary>
		/// Recursively scans a folder for solution files to parse.
		/// </summary>
		/// <param name="scanRoot">The root folder to scan.</param>
		/// <param name="pathContainsIgnores">Zero or more strings that cause folders to be ignored if any
		/// part of the full path name contains one of the strings. The comparison is case insensitive and
		/// use simple string comparison, <b>not</b> a regular expression.</param>
		/// <returns>An array of <see cref="Ref"/> objects containing the results of scanning and parsing.</returns>
		public static Sln[] Scan(DirectoryInfo scanRoot, params string[] pathContainsIgnores)
		{
			Regex[] regs = (pathContainsIgnores ?? Enumerable.Empty<string>()).Select(s => new Regex(Regex.Escape(s), RegexOptions.IgnoreCase)).ToArray();
			// Pass 1 - Get solution files and all child projects they contain.
			var query1 = from f in scanRoot.EnumerateFiles("*.sln", SearchOption.AllDirectories).Where(f => !regs.Any(i => i.IsMatch(f.FullName)))
						 let ProjFiles = File.ReadLines(f.FullName)
							 .Select(l => Regex.Match(l, @"(?<=(?:FAE04EC0|9A19103F).+"".+"".+"".+)""(.+?)"""))
							 .Where(m => m.Success)
							 .Select(m => Path.Combine(f.DirectoryName, m.Groups[1].Value))
							 .ToArray()
						 select new { SlnFile = f.FullName, ProjFiles };
			// Pass 2 - Add child references to each project.
			XNamespace ns = "http://schemas.microsoft.com/developer/msbuild/2003";
			var query2 = from t in query1
						 let SlnFile = Path.GetFileNameWithoutExtension(t.SlnFile)
						 let projs = from pf in t.ProjFiles.Where(pf => File.Exists(pf) && !regs.Any(i => i.IsMatch(pf)))
									let doc = XDocument.Load(pf)
									let refs = doc.Root.Descendants(ns + "Reference")
										.Select(e => (string)e.Attribute("Include"))
										.Select(inc => Regex.Match(inc, @"(.+?), Version=(.+?),"))
										.Where(m => m.Success)
										.Select(m => new Ref() { Name = m.Groups[1].Value, Ver = m.Groups[2].Value })
										.ToArray()
									let projrefs = doc.Root.Descendants(ns + "ProjectReference")
										.Select(e => (string)e.Attribute("Include"))
										.Select(inc => Path.GetFileNameWithoutExtension(inc))
										.Select(n => new Ref() { Name = n, Ver = null, IsPackage = false })
										.ToArray()
									let packrefs = doc.Root.Descendants("PackageReference").Select(r => new Ref() { Name = (string)r.Attribute("Include"), Ver = (string)r.Attribute("Version"), IsPackage = true })
									let allrefs = refs.Concat(packrefs).Concat(projrefs).ToArray()
									let tf = (string)doc.Root.Descendants(ns + "TargetFrameworkVersion").FirstOrDefault() ?? (string)doc.Root.Descendants("TargetFramework").FirstOrDefault() ?? (string)doc.Root.Descendants("TargetFrameworks").FirstOrDefault()
									where allrefs.Length > 0
									select new Proj() { Name = Path.GetFileNameWithoutExtension(pf), References = allrefs, IsSdk = doc.Root.Attribute("Sdk") != null, TargetFramework = tf }
						 where projs.Count() > 0
						 select new Sln() { Name = SlnFile, Projects = projs.ToArray() };
			return query2.ToArray();
		}
	}

	public sealed class Sln
	{
		public Guid Uid { get; } = Guid.NewGuid();
		public string Name { get; set; }
		public Proj[] Projects { get; set; }
		public override string ToString() => $"(,{Name},#{Projects.Length},{Uid})";
	}

	public sealed class Proj
	{
		public Guid Uid { get; } = Guid.NewGuid();
		public string Name { get; set; }
		public Ref[] References { get; set; }
		public bool IsSdk { get; set; }
		public string TargetFramework { get; set; }
		public override string ToString() => $"({Name},#{References.Length},{IsSdk},{TargetFramework},{Uid})";
	}
	public sealed class Ref : IEquatable<Ref>
	{
		public Guid Uid { get; } = Guid.NewGuid();
		public string Name { get; set; }
		public string Ver { get; set; }
		public bool IsPackage { get; set; }
		public override string ToString() => $"({Name},{Ver},{IsPackage},{Uid})";

		public bool Equals(Ref other)
		{
			return Name == other.Name && Ver == other.Ver;
		}
		public override int GetHashCode() => $"{Name}+{Ver}".GetHashCode();
	}
}
