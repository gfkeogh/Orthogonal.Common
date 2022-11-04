using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic.SolutionScan
{
	/// <summary>
	/// Scans a folder for C# project files and generates a set of classes that can be used to create
	/// reports and cross-references of solutions, projects and references.
	/// </summary>
	public sealed class Scanner
	{
		DirectoryInfo dir;
		string[] _excludes;
		readonly ElemComparer ecomp = new ElemComparer();
		readonly Guid[] CsprojTypes = new Guid[]
		{
			new Guid("9A19103F-16F7-4668-BE54-9A1E7A4F7556"),
			new Guid("FAE04EC0-301F-11D3-BF4B-00C04F79EFBC")
		};

		/// <summary>
		/// Constructs a solution scanner.
		/// </summary>
		public Scanner()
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
			_excludes = excludes?.Length > 0 ? excludes : new string[0];
			var source = dir.EnumerateFiles("*.sln", SearchOption.AllDirectories)
				.Where(f => _excludes.Length == 0 || !_excludes.Any(e => Regex.IsMatch(f.FullName, Regex.Escape(e), RegexOptions.IgnoreCase)));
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
								FullRelPath = new DirectoryInfo(Path.Combine(sln.DirectoryName, relpath)).FullName,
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
			if (!File.Exists(proj.FullRelPath))
			{
				proj.Error = "File not found";
				proj.References = new Reference[0];
				return;
			}
			var doc = XDocument.Load(proj.FullRelPath);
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
			FillProjectFileInfo(proj, doc);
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
			string asmname = props.FirstOrDefault(p => p.Name.LocalName == "AssemblyName")?.Value;
			if (asmname != proj.Name)
			{
				proj.AssemblyName = asmname;
			}

			string[] allrefs = doc.Root.Descendants(ns + "Reference").Select(r => (string)r.Attribute("Include")).Where(r => r != null).ToArray();
			if (allrefs.Any(r => allrefs.Contains("WindowsBase") && allrefs.Contains("PresentationCore") && allrefs.Contains("PresentationFramework")))
			{
				proj.HasWPF = true;
			}
			if (allrefs.Contains("System.Windows.Forms"))
			{
				proj.HasWinForms = true;
			}
			var testrefs = new string[]
			{
				"Microsoft.VisualStudio.Test",
				"Microsoft.VisualStudio.QualityTools"
			};
			if (allrefs.Any(a => testrefs.Any(r => a.StartsWith(r, StringComparison.OrdinalIgnoreCase))))
			{
				proj.HasMSTest = true;
			}
			var aspnetrefs = new string[]
			{
				"Swashbuckle.",
				"Microsoft.AspNetCore.",
				"Microsoft.Web.",
				"System.Web."
			};
			if (allrefs.Any(a => aspnetrefs.Any(r => a.StartsWith(r, StringComparison.OrdinalIgnoreCase))))
			{
				proj.HasAspNet = true;
			}
			if (allrefs.Any(a => a.StartsWith("log4net")))
			{
				proj.HasLog4net = true;
			}

			XElement[] elems = doc.Root.Elements(ns + "PropertyGroup").Where(pg => (string)pg.Attribute("Condition") == null).SelectMany(r => r.Elements()).OrderBy(e => e.Name.LocalName).ToArray();
			var pgmap = elems.Distinct(ecomp).ToDictionary(e => e.Name.LocalName, e => (string)e);
			proj.OutputType = pgmap.TryGetValue("OutputType", out string ot) ? ot : null;

			var packs1 = doc.Root.Elements(ns + "ItemGroup")
				.SelectMany(e => e.Elements(ns + "Reference"))
				.Where(x => x.Element(ns + "HintPath")?.Value.Contains("packages\\") == true)
				.Select(x => (string)x.Attribute("Include"))
				.Select(y => Regex.Match(y, @"^(.+?), Version=([^,]+)"))
				.Where(m => m.Success)
				.Select(m => new Reference() { Name = m.Groups[1].Value, Version = ReduceVer(m.Groups[2].Value), Project = proj, IsProjectRef = false })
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
			// Process the Sdk <PropertyGroup> child elements.

			var pgmap = doc.Root.Elements("PropertyGroup").SelectMany(r => r.Elements()).Distinct(ecomp).ToDictionary(e => e.Name.LocalName, e => (string)e);
			string tfx = pgmap.TryGetValue("TargetFramework", out string s) ? s : null;
			if (tfx == null)
			{
				tfx = pgmap.TryGetValue("TargetFrameworks", out s) ? s : null;
			}
			if (tfx != null)
			{
				proj.TargetFrameworks = tfx.Split(';');
			}
			string asmname = pgmap.TryGetValue("AssemblyName", out s) ? s : null;
			if (asmname != proj.Name)
			{
				proj.AssemblyName = asmname;
			}
			proj.HasWPF = pgmap.TryGetValue("UseWPF", out s) ? bool.Parse(s) : (bool?)null;
			proj.HasWinForms = pgmap.TryGetValue("UseWindowsForms", out s) ? bool.Parse(s) : (bool?)null;
			proj.OutputType = pgmap.TryGetValue("OutputType", out s) ? s : null;

			// Parse these Sdk ItemGroups elements:
			// <PackageReference Include="Curiosity.SPSS" Version="1.2.1" />

			XElement[] packrefsElems = doc.Root.Descendants("PackageReference").ToArray();
			string[] packrefs = packrefsElems.Select(e => (string)e.Attribute("Include")).ToArray();
			if (packrefs.Any(r => r.StartsWith("MSTest.Test", StringComparison.OrdinalIgnoreCase)))
			{
				proj.HasMSTest = true;
			}
			if (packrefs.Any(r => r.ToUpper().Contains("log4")))
			{
				proj.HasLog4net = true;
			}
			var ref1 = packrefsElems.Select(p => new Reference()
			{
				Name = (string)p.Attribute("Include"),
				Version = ReduceVer((string)p.Attribute("Version")),
				Project = proj
			});

			// Parse these Sdk ItemGroup elements:
			// <ProjectReference Include="..\RCS.Carbon.Variables\RCS.Carbon.Variables.csproj" />

			var ref2 = from pr in doc.Root.Descendants("ProjectReference")
					   let inc = (string)pr.Attribute("Include")
					   select new Reference()
					   {
						   Name = Path.GetFileNameWithoutExtension(inc),
						   Version = GuessRelativeProjectVersion(proj, inc),
						   Project = proj,
						   IsProjectRef = true
					   };

			proj.References = ref1.Concat(ref2).ToArray();
		}

		/// <summary>
		/// Attempts to determine the version of a project reference. The path is probably
		/// relative to the current project. Try to parse the reference project which may
		/// be old or new format to find the name of the output assembly, then look for the
		/// assubmly file and get the file version info. This is all rather fragile and has
		/// been known to fail when there are both DLL and EXE files of the same name, and
		/// it can get mixed-up when there are both Debug and Release duplicates. It really
		/// needs more work, but it's okay with simple cases.
		/// </summary>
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
					if (sdkver != null) return ReduceVer(sdkver);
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
					return ReduceVer(info.FileVersion);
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

		void FillProjectFileInfo(Project proj, XDocument doc)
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
			// COMPLEXITY WARNING -- Some .NET Core projects generate both a DLL file and an EXE stub.
			// We take the newest matching file that contains valid Assembly Name information.
			var outtup = new DirectoryInfo(proj.FullDirname).EnumerateFiles($"{asmname}.*", SearchOption.AllDirectories)
				.Where(f => Regex.IsMatch(f.Extension, @"(\.exe|\.dll)", RegexOptions.IgnoreCase))
				.OrderBy(f => f.CreationTimeUtc)
				.Select(f => new { File = f, An = GetAN(f) })
				.Where(x => x.An != null)
				.LastOrDefault();
			if (outtup != null)
			{
				proj.ProcessorArchitecture = outtup.An.ProcessorArchitecture.ToString();
				proj.PublicKeyToken = outtup.An.GetPublicKeyToken();
				proj.Culture = outtup.An.CultureInfo.Name.Length == 0 ? null : outtup.An.CultureInfo.Name;
				proj.Version = ReduceVer(outtup.An.Version);
				var fvi = FileVersionInfo.GetVersionInfo(outtup.File.FullName);
				string v2 = ReduceVer(fvi.FileVersion);
				if (v2 != proj.Version)
				{
					proj.FileVersion = ReduceVer(v2);
				}
				v2 = ReduceVer(fvi.ProductVersion);
				if (v2 != proj.Version)
				{
					proj.InfoVersion = ReduceVer(v2);
				}
				proj.Title = fvi.FileDescription;
				proj.Company = fvi.CompanyName;
				proj.Product = fvi.ProductName;
				proj.Copyright = fvi.LegalCopyright;
				proj.Trademark = fvi.LegalTrademarks;
				proj.Description = fvi.Comments;
			}
		}

		static AssemblyName GetAN(FileInfo file)
		{
			try
			{
				return AssemblyName.GetAssemblyName(file.FullName);
			}
			catch (BadImageFormatException)
			{
				return null;
			}
		}

		static string ReduceVer(Version v)
		{
			if (v.Revision != 0) return v.ToString();
			return $"{v.Major}.{v.Minor}.{v.Build}";
		}

		static string ReduceVer(string v)
		{
			if (v == null) return null;
			string[] parts = v.Split('.');
			if (parts.ElementAtOrDefault(3) == "0") return string.Join(".", parts.Take(3));
			return v;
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
