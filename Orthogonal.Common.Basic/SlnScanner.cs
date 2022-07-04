using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Use the <see cref="SolutionScanner"/> class instead -- Utility class to scan for Visual Studio solutions and parse the child nest of projects and references.
	/// The results can be used to generate miscellaneous cross-reference reports.
	/// </summary>
	[Obsolete("Use the SolutionScanner class instead for more detailed and accurate results.")]
	public static class SlnScanner
	{
		/// <summary>
		/// Recursively scans a folder for solution files to parse.
		/// </summary>
		/// <param name="scanRoot">The root folder to scan.</param>
		/// <param name="pathContainsIgnores">Zero or more strings that cause folders to be ignored if any
		/// part of the fully qualified solution or project file names contains one of the strings.
		/// The comparison is case insensitive and use simple string comparison, <b>not</b> a regular expression.</param>
		/// <returns>An XML fragment containing the results of scanning and parsing.</returns>
		public static XElement Scan(DirectoryInfo scanRoot, params string[] pathContainsIgnores)
		{
			Regex[] regs = (pathContainsIgnores ?? Enumerable.Empty<string>()).Select(s => new Regex(Regex.Escape(s), RegexOptions.IgnoreCase)).ToArray();
			// Pass 1 - Get solution files and all child projects they contain.
			var query1 = from f in scanRoot.EnumerateFiles("*.sln", SearchOption.AllDirectories).Where(f => !regs.Any(i => i.IsMatch(f.FullName)))
						 let ProjFiles = File.ReadLines(f.FullName)
							 .Select(l => Regex.Match(l, @"(?<=(?:FAE04EC0|9A19103F).+"".+"".+"".+)""(.+?)"""))
							 .Where(m => m.Success)
							 .Select(m => Path.Combine(f.DirectoryName, m.Groups[1].Value))
							 .ToArray()
						 orderby f.Name.ToUpper()
						 select new { f.FullName, ProjFiles };
			// Pass 2 - Add child references to each project.
			string RefName(string value) => value.Contains(@"\") ? Path.GetFileNameWithoutExtension(value) : value;
			string TrimVer(string ver)
			{
				if (ver == null) return null;
				while (ver.EndsWith(".0") && ver.Count(c => c == '.') >= 2)
					ver = ver.Substring(0, ver.Length - 2);
				return ver;
			}
			XNamespace ns = "http://schemas.microsoft.com/developer/msbuild/2003";
			var query2 = from t in query1
						 let projs = from pf in t.ProjFiles.Where(pf => File.Exists(pf) && !regs.Any(i => i.IsMatch(pf)))
									 let doc = XDocument.Load(pf)
									 let refs = doc.Root.Descendants(ns + "Reference")
										 .Select(e => (string)e.Attribute("Include"))
										 .Select(inc => Regex.Match(inc, @"(.+?), Version=(.+?),"))
										 .Where(m => m.Success)
										 .Select(m => new { Name = m.Groups[1].Value, Ver = m.Groups[2].Value, Type = "Reference" })
										 .ToArray()
									 let projrefs = doc.Root.Descendants(ns + "ProjectReference")
										 .Select(e => (string)e.Attribute("Include"))
										 .Select(n => new { Name = RefName(n), Ver = (string)null, Type = "ProjectReference" })
										 .ToArray()
									 let packrefs = doc.Root.Descendants("PackageReference")
										 .Select(r => new { Name = RefName((string)r.Attribute("Include")), Ver = (string)r.Attribute("Version"), Type = "PackageReference" })
										 .ToArray()
									 let References = refs.Concat(packrefs).Concat(projrefs).OrderBy(r => r.Name.ToUpper()).ToArray()
									 let TargetFramework = (string)doc.Root.Descendants(ns + "TargetFrameworkVersion").FirstOrDefault() ?? (string)doc.Root.Descendants("TargetFramework").FirstOrDefault() ?? (string)doc.Root.Descendants("TargetFrameworks").FirstOrDefault()
									 orderby Path.GetFileNameWithoutExtension(pf).ToUpper()
									 select new { Filename = pf, References, IsSdk = doc.Root.Attribute("Sdk") != null, TargetFramework }
						 where projs.Count() > 0
						 select new { Fullname = t.FullName, Projects = projs.ToArray() };
			// Convert the final query into XML
			return new XElement("solutionScan", new XAttribute("machine", Environment.MachineName), new XAttribute("scanRoot", scanRoot.FullName),new XAttribute("utc", DateTime.UtcNow),
				query2.Select(q => new XElement("solution", new XAttribute("filename", q.Fullname),
					q.Projects.Select(p => new XElement("project", new XAttribute("filename", p.Filename), p.TargetFramework == null ? null : new XAttribute("framework", p.TargetFramework), new XAttribute("isSdk", p.IsSdk),
						p.References.Select(r => new XElement("reference", new XAttribute("name", r.Name), r.Ver == null ? null : new XAttribute("version", TrimVer(r.Ver)), new XAttribute("type", r.Type))
					))
				))
			));
		}
	}
}
