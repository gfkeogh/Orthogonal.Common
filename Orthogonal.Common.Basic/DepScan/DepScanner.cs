using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

#nullable enable

namespace Orthogonal.Common.Basic.DepScan
{
	/// <summary>
	/// A utility class that can recursively scan a folder for Visual Studio solution (.sln) and C# project (.csproj) files and create
	/// arrays of results that define the relationships between solutions, projects and referenced or dependent libraries and packages.
	/// The arrays can be used to generate reports or search screens to help developers understand the complex relationships that may
	/// form in large development environments. This class was only created for internal use at Nancy Street, but it's included in this
	/// package just in case other developers might find it useful.
	/// </summary>
	public sealed partial class DepScanner
	{
		readonly DirectoryInfo scanDir;
		readonly CancellationTokenSource cts = new CancellationTokenSource();
		static readonly DirectoryInfo CacheDir = new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".nuget\packages"));
		readonly Dictionary<string, XElement[]> specMap = new Dictionary<string, XElement[]>(StringComparer.OrdinalIgnoreCase);
		readonly Dictionary<string, ReferenceData> refMap = new Dictionary<string, ReferenceData>();
		static readonly Guid[] CsprojTypes = new Guid[]
		{
			new Guid("9A19103F-16F7-4668-BE54-9A1E7A4F7556"),
			new Guid("FAE04EC0-301F-11D3-BF4B-00C04F79EFBC")
		};

		/// <summary>
		/// Constructs a dependency scanner class over a specified folder name which is the root of the recursive scan processing.
		/// </summary>
		/// <param name="foldername">The name of the root folder for scan processing.</param>
		public DepScanner(string foldername)
		{
			scanDir = new DirectoryInfo(foldername);
		}

		/// <summary>
		/// Asynchronously cancels scan processing. NOTE: NOT IMPLEMENTED YET.
		/// </summary>
		public void CancelScan()
		{
			cts.Cancel();
		}

		/// <summary>
		/// Starts scan processing. Scan processing of the file-system is internally parallelised, but this method
		/// is blocking. Callers may prefer to run this method on a worker thread.
		/// </summary>
		/// <param name="progress">An optional progress reporting callback.</param>
		/// <param name="excludes">An optional array of strings that can be used to exlcude directories and files
		/// from the scanning process. If any part of the fully qualified scan file name matches any of the exclude
		/// strings then the file is skipped. The comparison is case insensitive.</param>
		/// <returns>A class containing arrays of information about the relationships between solutions,
		/// projects and dependent libraries.</returns>
		public ScanResult Scan(string[]? excludes = null, IProgress<string>? progress = null)
		{
			var watch = new Stopwatch();
			watch.Start();
			specMap.Clear();
			refMap.Clear();
			Regex[] regs = excludes?.Select(e => new Regex(Regex.Escape(e), RegexOptions.IgnoreCase)).ToArray() ?? Array.Empty<Regex>();
			var source = scanDir.EnumerateFiles("*", SearchOption.AllDirectories);
			var po = new ParallelOptions() { CancellationToken = cts.Token, MaxDegreeOfParallelism = 1 };
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			// Build sets of solutions and projects.
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			var solset = new ConcurrentBag<SolutionData>();
			var projset = new ConcurrentBag<ProjectData>();
			Parallel.ForEach(source, po, (f) =>
			{
				if (regs.Any(r => r.IsMatch(f.FullName))) return;
				if (string.Compare(f.Extension, ".sln", true) == 0)
				{
					var sol = SolutionFileToData(f);
					solset.Add(sol);
				}
				else if (string.Compare(f.Extension, ".csproj", true) == 0)
				{
					progress?.Report(f.FullName);
					var proj = CsprojFileToData(f);
					projset.Add(proj);
				}
			});
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			// Set references from solutions --> projects.
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			foreach (var sol in solset)
			{
				foreach (var sp in sol.ProjectRefs)
				{
					sp.ProjectLink = projset.FirstOrDefault(ps => string.Compare(ps.File.FullName, sp.FullName, StringComparison.OrdinalIgnoreCase) == 0);
				}
			}
			watch.Stop();
			return new ScanResult(
				solset.OrderBy(s => s.File.FullName.ToUpperInvariant()).ToArray(),
				projset.OrderBy(p => p.File.FullName.ToUpperInvariant()).ToArray(),
				refMap.Select(x => x.Value).OrderBy(r => r.PackageName.ToUpperInvariant()).ThenBy(r => r.Version).ToArray(),
				watch.Elapsed
			);
		}

		/// <summary>
		/// Parses and extracts information from a solution (.sln) file.
		/// </summary>
		static SolutionData SolutionFileToData(FileInfo file)
		{
			string? format = null;
			string? version = null;
			string? minversion = null;
			string? vsversion = null;
			var projlist = new List<SolProject>();
			using (var reader = new StreamReader(file.FullName))
			{
				string? line = reader.ReadLine();
				while (line != null)
				{
					var m = Regex.Match(line, @"Format Version (.+)");
					if (m.Success)
					{
						format = m.Groups[1].Value;
					}
					m = Regex.Match(line, @"VisualStudioVersion = (.+)");
					if (m.Success)
					{
						version = m.Groups[1].Value;
					}
					m = Regex.Match(line, @"MinimumVisualStudioVersion = (.+)");
					if (m.Success)
					{
						minversion = m.Groups[1].Value;
					}
					m = Regex.Match(line, @"Visual Studio Version (.+)");
					if (m.Success)
					{
						vsversion = m.Groups[1].Value;
					}
					m = Regex.Match(line, "\\(\"{(.+)}\"\\) = \"(.+?)\", \"(.+?)\"");
					if (m.Success)
					{
						var type = Guid.Parse(m.Groups[1].Value);
						string projname = m.Groups[2].Value;
						string relpath = m.Groups[3].Value;
						if (CsprojTypes.Contains(type))
						{
							string fullRelPath = Path.Combine(file.DirectoryName!, relpath);
							var relfile = new FileInfo(fullRelPath);
							var proj = new SolProject(projname, relpath, relfile.FullName);
							projlist.Add(proj);
						}
					}
					line = reader.ReadLine();
				}
			}
			return new SolutionData(file, format, version, minversion, vsversion, projlist.ToArray());
		}

		/// <summary>
		/// Determines the format of a project (.csproj) file.
		/// </summary>
		ProjectData CsprojFileToData(FileInfo file)
		{
			var doc = XDocument.Load(file.FullName);
			var sdk = (string?)doc.Root!.Attribute("Sdk");
			if (sdk == null)
			{
				return ParseFrameworkProj(file, doc);
			}
			else
			{
				return ParseSdkProj(file, sdk, doc);
			}
		}

		/// <summary>
		/// Parses and extracts information from a modern Sdk style project file.
		/// </summary>
		ProjectData ParseSdkProj(FileInfo file, string sdk, XDocument doc)
		{
			var root = doc.Root!;
			var propmap = root.Elements("PropertyGroup").SelectMany(e => e.Elements()).ToLookup(p => p.Name, p => p.Value);
			string? GetProp(string name) => propmap!.FirstOrDefault(x => x.Key == name)?.First();
			var version = GetProp("Version");
			var infover = GetProp("InformationalVersion");
			var company = GetProp("Company");
			var outtype = GetProp("OutputType");
			var desc = GetProp("Description");
			var authors = GetProp("Authors");
			var product = GetProp("Product");
			var title = GetProp("Title");
			var copyright = GetProp("Copyright");
			var packnotes = GetProp("PackageReleaseNotes");
			var signasm = bool.TryParse(GetProp("SignAssembly"), out bool sign) ? sign : false;
			var signname = GetProp("AssemblyOriginatorKeyFile");
			byte[]? modulus = null;
			if (signasm && signname != null)
			{
				var signfile = new FileInfo(Path.Combine(file.DirectoryName!, signname));
				if (signfile.Exists)
				{
					var rsa = new RSACryptoServiceProvider();
					rsa.ImportCspBlob(File.ReadAllBytes(signfile.FullName));
					var rsaparams = rsa.ExportParameters(false);
					modulus = new byte[8];
					Buffer.BlockCopy(rsaparams.Modulus!, 0, modulus, 0, modulus.Length);
				}
			}
			string[]? tfms = null;
			var tf = GetProp("TargetFramework");
			if (tf != null)
			{
				tfms = new string[] { tf };
			}
			else
			{
				var tfs = GetProp("TargetFrameworks");
				if (tfs != null)
				{
					tfms = tfs.Split(';');
				}
			}
			var projdata = new ProjectData(file, sdk, version == null ? null : SafeVer(version), infover, outtype, company, desc, authors, product, title, copyright, packnotes, tfms, modulus);
			var temprefs = root.Elements("ItemGroup").SelectMany(e => e.Elements("PackageReference"))
				.Select(e => new { Include = (string)e.Attribute("Include")!, Version = (string?)e.Attribute("Version") ?? e.Element("Version")?.Value })
				.Select(x => new ReferenceData(x.Include, SafeVer(x.Version!)!, true, 0))
				.ToArray();
			projdata.Refs = temprefs.Select(r => FillReferencesRecursive(projdata, r, 1)).ToArray();
			return projdata;
		}

		/// <summary>
		/// Parses and extracts information from a traditional .NET Framework style project file.
		/// </summary>
		ProjectData ParseFrameworkProj(FileInfo file, XDocument doc)
		{
			XNamespace ns = doc.Root!.GetDefaultNamespace();
			var props = doc.Root!.Elements(ns + "PropertyGroup")
				.SelectMany(e => e.Elements())
				.ToLookup(e => e.Name.LocalName, e => e.Value);
			string? GetProp(string name) => props!.FirstOrDefault(x => x.Key == name)?.First();
			string? tfm = GetProp("TargetFrameworkVersion");
			var tfms = tfm == null ? null : new string[] { tfm };
			string? outputType = GetProp("OutputType");
			var projdata = new ProjectData(file, null, null, null, outputType, null, null, null, null, null, null, null, tfms);
			var temprefs = doc.Root!.Elements(ns + "ItemGroup")
				.SelectMany(e => e.Elements(ns + "Reference"))
				.Select(x => Regex.Match((string?)x.Attribute("Include") ?? string.Empty, @"^(.+?), Version=(.+?),"))
				.Where(m => m.Success)
				.Select(m => new ReferenceData(m.Groups[1].Value, SafeVer(m.Groups[2].Value)!, true, 0))
				.ToArray();
			projdata.Refs = temprefs.Select(r => FillReferencesRecursive(projdata, r, 1)).ToArray();
			return projdata;
		}

		/// <summary>
		/// Recursively walks down the dependency tree of packages and library references.
		/// There can be very large numbers of deep dependencies, so some tricky and delicate
		/// optimisation is performed to avoid creating duplicate mini-trees with the same root
		/// package. Reads of the user NuGet cache files are also cached for a large performance
		/// improvement.
		/// </summary>
		ReferenceData FillReferencesRecursive(ProjectData projdata, ReferenceData packref, int depth)
		{
			if (refMap.TryGetValue(packref.Key, out var oldref)) return oldref;
			refMap.Add(packref.Key, packref);
			//Trace.WriteLine($"packMap add {packref.Rid:X8} {packref.Key} {packref.IsProjectRef}");
			// A cache of the nuspec files really boosts performance.
			if (!specMap.TryGetValue(packref.Key, out var depelems))
			{
				var packdir = new DirectoryInfo(Path.Combine(CacheDir.FullName, packref.PackageName));
				if (!packdir.Exists)
				{
					packref.Message = $"Cache not found: {packdir.FullName}";
					return packref;
				}
				var dirtups = packdir.GetDirectories().Select(d => new { DirName = d.Name, Version = SafeVer(d.Name) }).Where(t => t.Version != null).OrderBy(v => v.Version).ToArray();
				string join1 = projdata.Tfms == null ? "NOTFM" : string.Join(";", projdata.Tfms);
				string join2 = string.Join(" | ", dirtups.Select(t => $"{t.DirName},{t.Version}"));
				//Trace.WriteLine($"#### {projdata.File.Name} {packref.Include} {packref.Version} | {join1} -> {join2}");
				var besttup = dirtups.TakeWhile(dv => dv.Version <= packref.Version).LastOrDefault() ?? dirtups.FirstOrDefault();
				if (besttup == null)
				{
					packref.Message = $"{packref.Version} no match in {join2}";
					return packref;
				}
				string specname = Path.Combine(packdir.FullName, besttup.DirName, $"{packref.PackageName}.nuspec");
				var specfile = new FileInfo(specname);
				if (!specfile.Exists)
				{
					packref.Message = $"File not found: {specfile.FullName}";
					return packref;
				}
				var specdoc = XDocument.Load(specfile.FullName);
				XNamespace ns = specdoc.Root!.GetDefaultNamespace();
				var gtups = specdoc.Root!.Descendants(ns + "group")
					.Select(e => new { Target = (string)e.Attribute("targetFramework")!, Elem = e })
					.Where(t => t.Target != null)
					.OrderBy(t => t.Target.ToUpperInvariant())
					.ToArray();
				string join3 = string.Join(" | ", gtups.Select(t => t.Target));
				// TODO Find the best package target framework for the project framework(s). What is NuGet's algorithm?
				// HACK There is a hard-coded list of 'best' package target frameworks to find. Need a proper algorithm.
				//Trace.WriteLine($"#### {projdata.File.Name} {packref.Include} {join1} -> {join3}");
				string[] BestPatterns = new string[] { @"\.NETStandard2\.0", @"\.NETStandard2\.1", @"net6\.0", @"net7\.0", @"net4\." };
				var bestg = BestPatterns
					.Select(p => gtups.FirstOrDefault(gt => Regex.IsMatch(gt.Target, p, RegexOptions.IgnoreCase)))
					.FirstOrDefault(x => x != null) ?? gtups.FirstOrDefault();
				depelems = bestg?.Elem.Elements(ns + "dependency").ToArray() ?? Array.Empty<XElement>();
				specMap.Add(packref.Key, depelems);
			}
			var temprefs = depelems
				.Select(e => new { Id = (string)e.Attribute("id")!, RawVer = (string)e.Attribute("version")! })
				.Select(x => new ReferenceData(x.Id, SafeVer(x.RawVer)!, false, depth))
				.ToArray();
			packref.Children = temprefs.Select(r => FillReferencesRecursive(projdata, r, 1)).ToArray();
			return packref;
		}

		/// <summary>
		/// This method is a hack to extract a version from a nuspec dependency element.
		/// It needs to be made strict and accurate.
		/// </summary>
		static Version? SafeVer(string value)
		{
			if (value == null) return null;
			// TODO Deal with parsing all the different syntax for coding versions in a nuspec file [ver] (ver) [ver,ver.*] etc
			// HACK Find the first possible piece of a version number and adjust it to be valid.
			var matches = Regex.Matches(value, "([0-9.]+)");
			if (matches.Count == 0) return null;
			value = matches.Cast<Match>().Last().Value.Trim('.');
			int[] parts = value.Split('.').Select(p => int.Parse(p)).ToArray();
			return new Version(parts.ElementAtOrDefault(0), parts.ElementAtOrDefault(1), parts.ElementAtOrDefault(2), parts.ElementAtOrDefault(3));
		}

		//[GeneratedRegex("\\(\"{(.+)}\"\\) = \"(.+?)\", \"(.+?)\"")]
		//private static partial Regex RegSolProj();
	}
}
