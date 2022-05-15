using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// Scans a folder for C# project files and generates a set of classes that can be used to create
	/// repors and cross-references of solutions, projects and references.
	/// </summary>
	public sealed class SolutionScanner
	{
		DirectoryInfo dir;
		string[] excludes;
		readonly ElemComparer ecomp = new ElemComparer();
		readonly Guid[] CsprojTypes = new Guid[]
		{
			new Guid("9A19103F-16F7-4668-BE54-9A1E7A4F7556"),
			new Guid("FAE04EC0-301F-11D3-BF4B-00C04F79EFBC")
		};

		/// <summary>
		/// Constructs a solution scanner.
		/// </summary>
		public SolutionScanner()
		{
		}

		/// <summary>
		/// Scans a folder for solutions to analyse.
		/// </summary>
		/// <param name="folderName">The name of the folder where scanning will recursively start.</param>
		/// <param name="excludes">An optional set of strings that can be used to exclude folders from scan
		/// processing. A folder will be excluded from scanning if any part of its full name contains any of
		/// the exclude strings. The comparison is case insensitive.</param>
		/// <returns>An enumerable set of <see cref="Solution"/> objects, each one containing <see cref="Project"/>
		/// children and <see cref="Reference"/> grand children.</returns>
		public IEnumerable<Solution> Scan(string folderName, params string[] excludes)
		{
			dir = new DirectoryInfo(folderName);
			this.excludes = excludes?.Length > 0 ? excludes : new string[0];
			var source = dir.EnumerateFiles("*.sln", SearchOption.AllDirectories)
				.Where(f => excludes.Length == 0 || !excludes.Any(e => Regex.IsMatch(f.FullName, Regex.Escape(e), RegexOptions.IgnoreCase)));
			foreach (FileInfo file in source)
			{
				yield return ParseSln(file);
			}
		}

		Solution ParseSln(FileInfo slnfile)
		{
			var sln = new Solution() { Filename = slnfile.FullName };
			using (var reader = new StreamReader(slnfile.FullName))
			{
				string line = reader.ReadLine();
				while (line != null)
				{
					var m = Regex.Match(line, @"Format Version (.+)");
					if (m.Success)
					{
						sln.Format = m.Groups[1].Value;
					}
					m = Regex.Match(line, @"VisualStudioVersion = (.+)");
					if (m.Success)
					{
						sln.Version = m.Groups[1].Value;
					}
					m = Regex.Match(line, @"\(""{(.+)}""\) = ""(.+?)"", ""(.+?)""");
					if (m.Success)
					{
						Guid type = Guid.Parse(m.Groups[1].Value);
						string projname = m.Groups[2].Value;
						string relpath = m.Groups[3].Value;
						if (CsprojTypes.Contains(type))
						{
							var proj = new Project()
							{
								Name = projname,
								RelPath = relpath,
								Solution = sln
							};
							sln.Projects.Add(proj);
							ScanProject(sln, proj);
						}
					}
					line = reader.ReadLine();
				}
				return sln;
			}
		}

		void ScanProject(Solution sln, Project proj)
		{
			if (!File.Exists(proj.FullFilename))
			{
				proj.Error = "File not found";
				proj.References = new Reference[0];
				return;
			}
			var doc = XDocument.Load(proj.FullFilename);
			var fvi = GetProjectFileInfo(proj, doc);
			InfoToProj(fvi, proj);
			string sdk = (string)doc.Root.Attribute("Sdk");
			if (sdk == null)
			{
				sdk = (string)doc.Root.Element("Import")?.Attribute("Sdk");
				proj.HasImport = true;
			}
			if (sdk == null)
			{
				ScanFrameworkProject(proj, doc);
				proj.Properties = ExtractFrameworkProperties(doc);
			}
			else
			{
				proj.Sdk = sdk;
				ScanSdkProject(proj, doc);
				proj.Properties = ExtractSdkProperties(doc);
			}
		}

		void ScanFrameworkProject(Project proj, XDocument doc)
		{
			XNamespace ns = doc.Root.GetDefaultNamespace();
			var props = doc.Root.Elements(ns + "PropertyGroup").SelectMany(e => e.Elements()).ToArray();
			string tf = props.FirstOrDefault(p => p.Name.LocalName == "TargetFrameworkVersion")?.Value;
			if (tf != null)
			{
				proj.TargetFrameworks = new string[] { tf };
			}
			var packs1 = doc.Root.Elements(ns + "ItemGroup")
				.SelectMany(e => e.Elements(ns + "Reference"))
				.Where(x => x.Element(ns + "HintPath")?.Value.Contains("packages\\") == true)
				.Select(x => (string)x.Attribute("Include"))
				.Select(y => Regex.Match(y, @"^(.+?), Version=([^,]+)"))
				.Where(m => m.Success)
				.Select(m => new Reference() { Name = m.Groups[1].Value, Version = m.Groups[2].Value, Project = proj, IsProjectRef = false })
				.ToArray();
			var packs2 = doc.Root.Elements(ns + "ItemGroup")
				.SelectMany(e => e.Elements(ns + "ProjectReference"))
				.Select(x => new { Name = (string)x.Element(ns + "Name"), RefPath = (string)x.Attribute("Include") })
				.Select(y => new Reference() { Name = y.Name, Version = GuessRelativeProjectVersion(proj, y.RefPath), Project = proj, IsProjectRef = true })
				.ToArray();
			proj.References = packs1.Concat(packs2).ToArray();
		}

		void ScanSdkProject(Project proj, XDocument doc)
		{
			var props = doc.Root.Elements("PropertyGroup").SelectMany(e => e.Elements()).ToArray();
			proj.TargetFrameworks = props.FirstOrDefault(p => p.Name == "TargetFrameworks")?.Value.Split(';');
			if (proj.TargetFrameworks == null)
			{
				string tf = (string)props.FirstOrDefault(p => p.Name == "TargetFramework");
				if (tf != null)
				{
					proj.TargetFrameworks = new string[] { tf };
				}
			}
			var packrefs = doc.Root.Elements("ItemGroup").SelectMany(e => e.Elements("PackageReference")).ToArray();
			proj.References = packrefs.Select(p => new Reference()
			{
				Name = (string)p.Attribute("Include"),
				Version = (string)p.Attribute("Version"),
				Project = proj
			}).ToArray();
		}

		string GuessRelativeProjectVersion(Project proj, string refpath)
		{
			if (refpath == null) return null;
			var relinfo = new FileInfo(Path.Combine(proj.FullDirname, refpath));
			if (relinfo.Exists)
			{
				string asmname = Path.GetFileNameWithoutExtension(relinfo.Name);
				var doc = XDocument.Load(relinfo.FullName);
				string sdk = (string)doc.Root.Attribute("Sdk");
				if (sdk != null)
				{
					string sdkver = (string)doc.Root.Elements("PropertyGroup").SelectMany(e => e.Elements()).FirstOrDefault(x => x.Name == "Version");
					if (sdkver != null) return sdkver;
				}
				else
				{
					XNamespace ns = doc.Root.GetDefaultNamespace();
					string outasm = (string)doc.Root.Elements(ns + "PropertyGroup").SelectMany(e => e.Elements()).FirstOrDefault(x => x.Name == ns + "AssemblyName");
					if (outasm != null && outasm != asmname)
					{
						asmname = outasm;
					}
				}
				var outfile = relinfo.Directory.EnumerateFiles($"{asmname}.*", SearchOption.AllDirectories)
					.FirstOrDefault(f => Regex.IsMatch(f.Extension, @"(\.exe|\.dll)", RegexOptions.IgnoreCase));
				if (outfile != null)
				{
					var info = FileVersionInfo.GetVersionInfo(outfile.FullName);
					return info.FileVersion;
				}
			}
			return null;
		}

		IDictionary<string, string> ExtractSdkProperties(XDocument doc)
		{
			var props = new Dictionary<string, string>();
			XElement[] elems = doc.Root.Elements("PropertyGroup").Where(pg => (string)pg.Attribute("Condition") == null).SelectMany(r => r.Elements()).OrderBy(e => e.Name.LocalName).ToArray();
			var propquery = from p in elems.Distinct(ecomp)
							let Key = p.Name.LocalName
							let Val = (string)p
							where !string.IsNullOrEmpty(Val)
							select new { Key, Val };
			foreach (var prop in propquery)
			{
				props.Add(prop.Key, prop.Val?.ToString());
			}
			return props;
		}

		IDictionary<string, string> ExtractFrameworkProperties(XDocument doc)
		{
			var props = new Dictionary<string, string>();
			XNamespace ns = doc.Root.GetDefaultNamespace();
			XElement[] elems = doc.Root.Elements(ns + "PropertyGroup").Where(pg => (string)pg.Attribute("Condition") == null).SelectMany(r => r.Elements()).OrderBy(e => e.Name.LocalName).ToArray();
			var propquery = from p in elems.Distinct(ecomp)
							let Key = p.Name.LocalName
							let Val = (string)p
							where !string.IsNullOrEmpty(Val)
							select new { Key, Val };
			foreach (var prop in propquery)
			{
				props.Add(prop.Key, prop.Val?.ToString());
			}
			return props;
		}

		FileVersionInfo GetProjectFileInfo(Project proj, XDocument doc)
		{
			string asmname = proj.PlainName;
			string projasmname = null;
			string sdk = (string)doc.Root.Attribute("Sdk");
			if (sdk != null)
			{
				projasmname = (string)doc.Root.Elements("PropertyGroup").SelectMany(p => p.Elements()).FirstOrDefault(e => e.Name == "AssemblyName");

			}
			else
			{
				XNamespace ns = doc.Root.GetDefaultNamespace();
				projasmname = (string)doc.Root.Elements(ns + "PropertyGroup").SelectMany(e => e.Elements()).FirstOrDefault(x => x.Name == ns + "AssemblyName");
			}
			if (projasmname != null && projasmname != asmname)
			{
				asmname = projasmname;
			}
			var outfile = new DirectoryInfo(proj.FullDirname).EnumerateFiles($"{asmname}.*", SearchOption.AllDirectories)
				.FirstOrDefault(f => Regex.IsMatch(f.Extension, @"(\.exe|\.dll)", RegexOptions.IgnoreCase));
			if (outfile != null)
			{
				return FileVersionInfo.GetVersionInfo(outfile.FullName);
			}
			return null;
		}

		static void InfoToProj(FileVersionInfo fvi, Project proj)
		{
			if (fvi != null)
			{
				proj.Version = fvi.FileVersion;
				proj.Company = fvi.CompanyName;
				proj.Product = fvi.ProductName;
				proj.Copyright = fvi.LegalCopyright;
				proj.Trademark = fvi.LegalTrademarks;
				proj.Description = fvi.FileDescription;
			}
		}

		sealed class ElemComparer : IEqualityComparer<XElement>
		{
			public bool Equals(XElement x, XElement y)
			{
				return x.Name.LocalName == y.Name.LocalName;
			}

			public int GetHashCode(XElement obj)
			{
				return obj.Name.LocalName.GetHashCode();
			}
		}
	}
}
