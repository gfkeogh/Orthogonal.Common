using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic.DepScan
{
	/// <summary>
	/// A utility class for developers to scan a folder for solution (*.sln*) files and parse their contents
	/// and then scan deeper into the child projects and the grandchildren library, package and project references
	/// to build collections that can be used to generate cress-reference reports or displays.
	/// </summary>
	/// <remarks>
	/// NOTE: This library has bugs in relative path handling and an experimental rewrite using modern
	/// tools and techniques is underway.
	/// </remarks>
	public sealed class Scanner
	{
		readonly DirectoryInfo _scandir;
		readonly IProgress<string> _progress;
		ConcurrentBag<SolutionData> solutionBag;
		ConcurrentDictionary<long, ProjectData> projectDict;
		ConcurrentDictionary<long, ReferenceData> referenceDict;
		ConcurrentDictionary<long, ProjectRefData> projrefDict;
		Regex[] ignoreRegs;
		readonly List<ILookup<string, string>> propsList = new List<ILookup<string, string>>();

		/// <summary>
		/// Constructs a solution scanner.
		/// </summary>
		/// <param name="ScanDir">The base folder for scan processing.</param>
		/// <param name="progress">An optional <see cref="Progress{T}"/> implementation to receive scan progress callbacks.</param>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="ScanDir"/> is null.</exception>
		/// <exception cref="DirectoryNotFoundException">Thrown if the <paramref name="ScanDir"/> does not exist.</exception>
		public Scanner(DirectoryInfo ScanDir, IProgress<string> progress = null)
		{
			_scandir = ScanDir ?? throw new ArgumentNullException(nameof(ScanDir));
			if (!_scandir.Exists) throw new DirectoryNotFoundException(_scandir.FullName);
			_progress = progress;
		}

		/// <summary>
		/// Starts asynchronous recursive scan processing through the directory specified in the class constructor.
		/// </summary>
		/// <param name="cancelToken">An optional cancellation token to cancel scan processing.</param>
		/// <param name="ignores">An optional array of values which will cause a solution or project file to be
		/// skipped from scanning if the full path of the file contains any of the ignore strings (case insensitive).</param>
		/// <returns>A Task whose asyncronous result contains the results of scan processing.</returns>
		public async Task<ScanResult> ScanAsync(CancellationToken? cancelToken, string[] ignores = null)
		{
			ignoreRegs = ignores?.Select(x => new Regex(Regex.Escape(x), RegexOptions.IgnoreCase)).ToArray();
			var start = DateTime.Now;
			var queue = new ConcurrentQueue<FileInfo>();
			solutionBag = new ConcurrentBag<SolutionData>();
			projectDict = new ConcurrentDictionary<long, ProjectData>();
			referenceDict = new ConcurrentDictionary<long, ReferenceData>();
			projrefDict = new ConcurrentDictionary<long, ProjectRefData>();
			Send($"Start scan {_scandir.FullName}");
			//propsMap = _scandir.EnumerateFiles("Directory.Build.props", SearchOption.AllDirectories).ToDictionary(f => f.FullName.ToUpperInvariant(), f => XElement.Parse(File.ReadAllText(f.FullName)));
			string[] goodSlnExts = new string[] { ".sln", ".slnx" };
#if NETFRAMEWORK
			foreach (var file in _scandir.EnumerateFiles("*.sln*", SearchOption.AllDirectories))
#else
			var opts = new EnumerationOptions() { RecurseSubdirectories = true, IgnoreInaccessible = true, ReturnSpecialDirectories = false };
			foreach (var file in _scandir.EnumerateFiles("*.sln*", opts))
#endif
			{
				if (!goodSlnExts.Any(g => string.Compare(g, file.Extension, StringComparison.OrdinalIgnoreCase) == 0)) continue;
				if (IsIgnored(file.FullName)) continue;
				queue.Enqueue(file);
			}
			Send($"Solution count = {queue.Count}");
			var errorset = new HashSet<string>();
			if (queue.Count > 0)
			{
				int pullercount = 1;// Math.Min(queue.Count, Math.Min(4, Environment.ProcessorCount));
				Send($"Puller count = {pullercount} [{Environment.ProcessorCount}]");
				var pullers = Enumerable.Range(1, pullercount).Select(seq => QueuePuller(seq, queue, errorset, cancelToken));
				await Task.WhenAll(pullers);
			}
			var result = new ScanResult(
				solutionBag.OrderBy(s => s.File.FullName.ToUpperInvariant()).ToArray(),
				projectDict.Values.OrderBy(p => p.SortKey).ToArray(),
				referenceDict.Values.OrderBy(r => r.Name.ToUpperInvariant()).ToArray(),
				projrefDict.Values.OrderBy(pr => pr.IncFile != null ? Path.GetFileNameWithoutExtension(pr.IncFile.Name) : pr.Name ?? pr.Include).ToArray(),
				DateTime.Now.Subtract(start),
				errorset.ToArray()
			);
			Send($"Scan complete [{result.Elapsed.TotalSeconds:F1}]");
			return result;
		}

		/// <summary>
		/// A consumer task that 'pulls' solution files from a thread safe queue for scanning.
		/// This method may called from multiple overlapping threads.
		/// </summary>
		async Task QueuePuller(int id, ConcurrentQueue<FileInfo> queue, HashSet<string> errorset, CancellationToken? cancelToken)
		{
			while (queue.TryDequeue(out var file))
			{
				try
				{
					cancelToken?.ThrowIfCancellationRequested();
					Send($"{id} Solution {file.FullName}");
					await SolutionFileToData(id, file);
				}
				catch (OperationCanceledException canex)
				{
					errorset.Add(canex.Message);
					Send($"{id} {canex.Message}");
					break;
				}
				catch (Exception ex)
				{
					errorset.Add(ex.Message);
					Send($"{id} {ex.Message}");
				}
			}
		}

		static readonly Guid[] CsprojTypes = new Guid[]
		{
			new Guid("9A19103F-16F7-4668-BE54-9A1E7A4F7556"),
			new Guid("FAE04EC0-301F-11D3-BF4B-00C04F79EFBC")
		};

		/// <summary>
		/// Scans down through one solution file. From March 2025 there are sln and slnx files.
		/// </summary>
		async Task SolutionFileToData(int id, FileInfo solfile)
		{
			if (string.Compare(solfile.Extension, ".slnx", true) == 0)
			{
				await ParseNewSoluton(id, solfile);
			}
			else
			{
				await ParseOldSoluton(id, solfile);
			}
		}

		/// <summary>
		/// Parse an slnx new format of solution file.
		/// </summary>
		async Task ParseNewSoluton(int id, FileInfo solfile)
		{
			var pidlist = new List<long>();
			long solutionId = Hash(solfile.FullName.ToUpperInvariant());
			var doc = XDocument.Load(solfile.FullName);
			foreach (var projelem in doc.Root.Descendants("Project"))
			{
				string projpath = (string)projelem.Attribute("Path");
				if (!projpath.EndsWith(".csproj", StringComparison.InvariantCultureIgnoreCase)) continue;
				Guid? projid = (Guid?)projelem.Attribute("Id");
				Guid? projtype = (Guid?)projelem.Attribute("Type");
				string projFullRelPath = Path.Combine(solfile.DirectoryName!, projpath);
				var projfile = new FileInfo(projFullRelPath);
				Send($"{id} Project {projfile.FullName}");
				long projectId = projfile.Exists ? Hash(projfile.FullName.ToUpperInvariant()) : Guid.NewGuid().GetHashCode() /* #### 32-bit */;
				pidlist.Add(projectId);
				// Guard against scanning the same project more than once.
				if (!projectDict!.ContainsKey(projectId))
				{
					string projName = Path.GetFileNameWithoutExtension(projfile.Name);
					var proj = new ProjectData(projectId, projtype ?? Guid.Empty, ProjectLanguage.CSharp, projName, projpath, projfile.Exists ? projfile : null);
					projectDict[projectId] = proj;
					await ScanCSProject(id, proj, solfile);
				}
			}
			var soldata = new SolutionData(solutionId, solfile, null, null, null, null, pidlist);
			solutionBag!.Add(soldata);
		}

		/// <summary>
		/// Parse the old traditional format of sln files.
		/// </summary>
		async Task ParseOldSoluton(int id, FileInfo solfile)
		{
			var pidlist = new List<long>();
			long solutionId = Hash(solfile.FullName.ToUpperInvariant());
			string format = null;
			string version = null;
			string minversion = null;
			string vsversion = null;
			using var reader = new StreamReader(solfile.FullName);
			string line = await reader.ReadLineAsync();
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
					var projType = Guid.Parse(m.Groups[1].Value);
					string projName = m.Groups[2].Value;
					string projRelPath = m.Groups[3].Value;
					// Note that this utility only scans C# project files at the moment.
					if (CsprojTypes.Contains(projType))
					{
						string projFullRelPath = Path.Combine(solfile.DirectoryName!, projRelPath);
						var projfile = new FileInfo(projFullRelPath);
						Send($"{id} Project {projfile.FullName}");
						long projectId = projfile.Exists ? Hash(projfile.FullName.ToUpperInvariant()) : Guid.NewGuid().GetHashCode() /* #### 32-bit */;
						pidlist.Add(projectId);
						// Guard against scanning the same project more than once.
						if (!projectDict!.ContainsKey(projectId))
						{
							var proj = new ProjectData(projectId, projType, ProjectLanguage.CSharp, projName, projRelPath, projfile.Exists ? projfile : null);
							projectDict[projectId] = proj;
							await ScanCSProject(id, proj, solfile);
						}
					}
				}
				line = await reader.ReadLineAsync();
			}
			var soldata = new SolutionData(solutionId, solfile, format, version, minversion, vsversion, pidlist);
			solutionBag!.Add(soldata);
		}

		/// <summary>
		/// Scans down through one project.
		/// </summary>
		async Task ScanCSProject(int id, ProjectData projdata, FileInfo solfile)
		{
			if (projdata.File == null) return;
			if (IsIgnored(projdata.File.FullName)) return;
			var doc = XDocument.Load(projdata.File.FullName);
			var sdk = (string)doc.Root!.Attribute("Sdk");
			if (sdk == null)
			{
				ParseCSFrameworkProject(id, projdata, doc, solfile);
			}
			else
			{
				projdata.Sdk = sdk;
				ParseCSSdkProject(id, projdata, doc, solfile);
			}
			await Task.CompletedTask;   //####
		}

		bool IsIgnored(string value) => ignoreRegs?.Length > 0 && ignoreRegs.Any(reg => reg.IsMatch(value));

		/// <summary>
		/// Parses the contents of a .NET Framework legacy project file.
		/// </summary>
		void ParseCSFrameworkProject(int _, ProjectData projdata, XDocument doc, FileInfo solfile)
		{
			XNamespace ns = doc.Root!.GetDefaultNamespace();
			var props = doc.Root!.Elements(ns + "PropertyGroup").SelectMany(e => e.Elements()).ToLookup(e => e.Name.LocalName, e => e.Value);

			#region ---- AssemblyInfo ----
			// A vast amount of legacy project information is stored in the 'AssemblyInfo.cs' file or it can be extracted
			// from the binary output. It's ambiguous where an 'Info' file might be, it could be shared in a parent folder
			// or even linked to some other location. Binary outputs can be in many possible unpredictable locations.
			// So for a legacy project, there is no deterministic way to get all of the information that could easily be
			// read from an Sdk project file. The best fallback is to search up through the solution folder tree for a
			// file named '*info*.cs' and attempt to parse it for the information. This is a very weak fallback.
			//var infofiles = solfile.Directory!.GetFiles("*info*.cs", SearchOption.AllDirectories);
			// TODO Parse the 'Info' files and merge and extract the most useful information.
			var infolist = new List<FileInfo>();
			// Collect self and children
			infolist.AddRange(projdata.File.Directory.GetFiles("*Info*.cs", SearchOption.AllDirectories));
			var infodir = projdata.File.Directory.Parent;
			while (infodir != null)
			{
				if (infodir.FullName.Length < solfile.Directory.FullName.Length) break;
				infolist.AddRange(infodir.GetFiles("*Info*.cs"));
				infodir = infodir.Parent;
			}
			if (infolist.Count > 0)
			{
				string[] infolines = infolist.SelectMany(f => File.ReadAllLines(f.FullName)).ToArray();
				static string GetInfo(string[] lines, string name) => lines.Select(line => Regex.Match(line, name)).FirstOrDefault(m => m.Success)?.Groups[1].Value;
				projdata.Product = GetInfo(infolines, @"Product\(""(.+?)""");
				projdata.Company = GetInfo(infolines, @"Company\(""(.+?)""");
				projdata.Title = GetInfo(infolines, @"Title\(""(.+?)""");
				projdata.Description = GetInfo(infolines, @"Description\(""(.+?)""");
				projdata.Copyright = GetInfo(infolines, @"Copyright\(""(.+?)""");
				projdata.Trademark = GetInfo(infolines, @"Trademark\(""(.+?)""");
				projdata.Version = SafeVer(GetInfo(infolines, @"AssemblyVersion\(""(.+?)"""));
				//???projdata.InformationalVersion = GetInfo(infolines, @"FileVersion\(""(.+?)""");
			}
			#endregion

			string GetProp(string name) => props!.FirstOrDefault(x => x.Key == name)?.First();
			string tfm = GetProp("TargetFrameworkVersion");
			projdata.TFMs = tfm == null ? null : new string[] { tfm };
			projdata.OutputType = GetProp("OutputType");
			projdata.AssemblyName = GetProp("AssemblyName");
			projdata.PostBuildEvent = GetProp("PostBuildEvent");
			//~~~~~~~~~~~~~~~~~~~
			// Direct references.
			//~~~~~~~~~~~~~~~~~~~
			var ridlist = new List<long>();
			var references = doc.Root!.Elements(ns + "ItemGroup").SelectMany(e => e.Elements(ns + "Reference")).ToArray();
			foreach (XElement reference in references)
			{
				string asmver = (string)reference.Attribute("Include");
				string name = SplitAsmVersion(asmver, out Version safever, out string culture, out long? token, out string processor);

				string hintpath = (string)reference.Element(ns + "HintPath");
				bool ispackage = false;
				FileInfo hintfile = null;
				Version usever = safever;
				if (hintpath != null)
				{
					/*
					<Reference Include="EntityFramework, Version=6.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089, processorArchitecture=MSIL">
					  <HintPath>..\packages\EntityFramework.6.5.2\lib\net45\EntityFramework.dll</HintPath>
					</Reference>
					*/
					ispackage = hintpath.Contains("packages\\") == true;
					var m = Regex.Match(hintpath, @"\w+\.([.0-9]+)\\");
					if (m.Success)
					{
						string hintver = m.Groups[1].Value.Trim('.');
						usever = SafeVer(hintver);
						//Debug.WriteLine($"#### {safever} --> {usever} {name}");
					}
					if (projdata.File != null)
					{
						string hintjoin = Path.Combine(projdata.File.DirectoryName, hintpath);
						var tempfile = new FileInfo(hintjoin);
						if (tempfile.Exists)
						{
							hintfile = tempfile;
						}
					}
				}

				long rid = Hash($"{name}+{usever}".ToUpperInvariant());
				ridlist.Add(rid);
				if (!referenceDict!.ContainsKey(rid))
				{
					var refdata = new ReferenceData(rid, name, usever, null, null, null, ispackage)
					{
						HintPath = hintfile?.FullName
					};
					referenceDict[rid] = refdata;
					//Trace.WriteLine($"ADD A {refdata}");
				}
			}
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			// New package reference elements.
			//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
			var prtups = doc.Root!.Elements(ns + "ItemGroup")
				.SelectMany(ig => ig.Elements(ns + "PackageReference"))
				.Select(x => new { Name = (string)x.Attribute("Include"), Safever = SafeVer((string)x.Element(ns + "Version")) })
				.ToArray();
			foreach (var prtup in prtups)
			{
				long rid = Hash($"{prtup.Name}+{prtup.Safever}".ToUpperInvariant());
				ridlist.Add(rid);
				var refdata = new ReferenceData(rid, prtup.Name, prtup.Safever, null, null, null, true);
				referenceDict[rid] = refdata;
				//Trace.WriteLine($"ADD B {refdata}");
			}

			projdata.ReferenceIds = ridlist.ToArray();
			projdata.HasWPF = references.Any(r => Regex.IsMatch(r.Attribute("Include")?.Value ?? "", "WindowsBase", RegexOptions.IgnoreCase));
			projdata.HasWinForms = references.Any(r => Regex.IsMatch(r.Attribute("Include")?.Value ?? "", "System.Windows.Forms", RegexOptions.IgnoreCase));
			projdata.HasLog4net = references.Any(r => Regex.IsMatch(r.Attribute("Include")?.Value ?? "", "log4net", RegexOptions.IgnoreCase));
			projdata.HasMvvmToolkit = references.Any(r => Regex.IsMatch(r.Attribute("Include")?.Value ?? "", "CommunityToolkit.Mvvm", RegexOptions.IgnoreCase));
			//~~~~~~~~~~~~~~~~~~~~
			// Project references.
			//~~~~~~~~~~~~~~~~~~~~
			var pridlist = new List<long>();
			var projrefs = doc.Root!.Elements(ns + "ItemGroup").SelectMany(e => e.Elements(ns + "ProjectReference")).ToArray();
			foreach (XElement projref in projrefs)
			{
				string inc = (string)projref.Attribute("Include");
				string name = (string)projref.Element(ns + "Name");
				long? prid = null;
				FileInfo incfile = null;
				string sdk = null;
				if (projdata.File != null)
				{
					string incname = Path.Combine(projdata.File.DirectoryName, inc);
					var testfile = new FileInfo(incname);
					if (testfile.Exists)
					{
						incfile = testfile;
						prid = Hash(testfile.FullName.ToUpperInvariant());
						sdk = GetSdk(incfile);
					}
				}

				prid ??= Hash((name ?? inc).ToUpperInvariant());     // Fallback hash of the Include Name 
				pridlist.Add(prid.Value);
				if (!projrefDict!.ContainsKey(prid.Value))
				{
					var prdata = new ProjectRefData(prid.Value, name, inc)
					{
						IncFile = incfile,
						Sdk = sdk
					};
					projrefDict[prid.Value] = prdata;
				}
			}
			projdata.ProjRefIds = pridlist.ToArray();
		}

		string GetSdk(FileInfo file)
		{
			try
			{
				using var reader = new StreamReader(file.FullName);
				string line = reader.ReadLine();
				if (line == null) return null;
				var m = Regex.Match(line, @"Sdk=""(.+)""");
				if (m.Success) return m.Groups[1].Value;
			}
			catch { }
			return null;
		}

		void PropsLookupToData(ProjectData projdata, ILookup<string, string> lookup)
		{
			string GetProp(string name) => lookup!.FirstOrDefault(x => x.Key == name)?.First();
			bool? GetBool(string name)
			{
				string value = GetProp(name);
				return value == null ? null : bool.TryParse(value, out bool b) ? b : (bool?)null;
			}
			projdata.Version ??= SafeVer(GetProp("Version"));
			projdata.InformationalVersion ??= GetProp("InformationalVersion");
			projdata.Company ??= GetProp("Company");
			projdata.OutputType ??= GetProp("OutputType");
			projdata.Description ??= GetProp("Description");
			projdata.Authors ??= GetProp("Authors");
			projdata.Product ??= GetProp("Product");
			projdata.Title ??= GetProp("Title");
			projdata.Copyright ??= GetProp("Copyright");
			projdata.Trademark ??= GetProp("Trademark");    // Does this exist?
			projdata.AssemblyName ??= GetProp("AssemblyName");
			projdata.PackageReleaseNotes ??= GetProp("PackageReleaseNotes");
			projdata.SignAssembly = GetBool("SignAssembly") ?? false;
			projdata.HasWPF = GetBool("UseWPF") ?? false;
			projdata.HasWinForms = GetBool("UseWindowsForms") ?? false;
			projdata.AssemblyOriginatorKeyFile ??= GetProp("AssemblyOriginatorKeyFile");
			var tf = GetProp("TargetFramework");
			if (tf != null)
			{
				projdata.TFMs ??= new string[] { tf };
			}
			else
			{
				var tfs = GetProp("TargetFrameworks");
				if (tfs != null)
				{
					projdata.TFMs ??= tfs.Split(';');
				}
			}
			var configs = GetProp("Configurations");
			if (configs != null)
			{
				projdata.Configurations = configs.Split(';');
			}
		}

		/// <summary>
		/// Parses the contents of a modern Sdk format project file.
		/// </summary>
		void ParseCSSdkProject(int _, ProjectData projdata, XDocument doc, FileInfo __)
		{
			#region Parent Props files
			// Enhancement in July 2024. A search must be made back up the project file's
			// directory tree for a the first 'Directory.Build.props' file, which must be
			// parsed to provide the defaults before the project file is parsed for the
			// override values.
			if (projdata.File != null)
			{
				propsList.Clear();
				XElement props = null;
				DirectoryInfo dir = projdata.File.Directory;
				while (dir != null && props == null)
				{
					string propfile = Path.Combine(dir.FullName, "Directory.Build.props");
					if (File.Exists(propfile))
					{
						var propdoc = XDocument.Load(propfile);
						var pg = propdoc.Root.Element("PropertyGroup");
						if (pg != null)
						{
							var lookup = pg.Elements().ToLookup(x => x.Name.LocalName, x => string.IsNullOrEmpty(x.Value) ? null : x.Value);
							propsList.Add(lookup);
						}
					}
					dir = dir.Parent;
				}
				// We now have a list of all parent props files back up to the drive root.
				// It turns out that build stops at the closest one, so we only need to
				// parse the first one.
				if (propsList.Count > 0)
				{
					PropsLookupToData(projdata, propsList[0]);
				}
			}
			#endregion
			var root = doc.Root!;
			var propmap = root.Elements("PropertyGroup").SelectMany(e => e.Elements()).ToLookup(p => p.Name.LocalName, p => string.IsNullOrEmpty(p.Value) ? null : p.Value);
			PropsLookupToData(projdata, propmap);
			if (projdata.SignAssembly == true && projdata.AssemblyOriginatorKeyFile != null)
			{
				var signfile = new FileInfo(Path.Combine(projdata.File!.DirectoryName, projdata.AssemblyOriginatorKeyFile));
				if (signfile.Exists)
				{
					using var rsa = new RSACryptoServiceProvider();
					rsa.ImportCspBlob(File.ReadAllBytes(signfile.FullName));
					var rsaparams = rsa.ExportParameters(false);
					projdata.Modulus = new byte[8];
					Buffer.BlockCopy(rsaparams.Modulus!, 0, projdata.Modulus, 0, projdata.Modulus.Length);
				}
			}
			var postelem = doc.Root.Elements("Target").FirstOrDefault(e => (string)e.Attribute("Name") == "PostBuild");
			if (postelem != null)
			{
				projdata.PostBuildEvent = (string)postelem.Element("Exec")?.Attribute("Command");
			}
			//~~~~~~~~~~~~~~~~~~~~
			// Library references.
			//~~~~~~~~~~~~~~~~~~~~
			var ridlist = new List<long>();
			var reftups = root.Descendants("PackageReference").Select(e => new { Name = (string)e.Attribute("Include") ?? (string)e.Attribute("Update"), Safever = SafeVer((string)e.Attribute("Version")) });
			foreach (var tup in reftups)
			{
				long rid = Hash($"{tup.Name}+{tup.Safever}".ToUpperInvariant());
				ridlist.Add(rid);
				if (!referenceDict!.ContainsKey(rid))
				{
					var refdata = new ReferenceData(rid, tup.Name, tup.Safever, null, null, null, true);
					referenceDict![rid] = refdata;
				}
			}
			projdata.ReferenceIds = ridlist.ToArray();
			projdata.HasLog4net = reftups.Any(t => Regex.IsMatch(t.Name, "log4net", RegexOptions.IgnoreCase));
			projdata.HasMvvmToolkit = reftups.Any(t => Regex.IsMatch(t.Name, "CommunityToolkit.Mvvm", RegexOptions.IgnoreCase));
			//~~~~~~~~~~~~~~~~~~~~
			// Project references.
			//~~~~~~~~~~~~~~~~~~~~
			var pridlist = new List<long>();
			foreach (var pr in root.Descendants("ProjectReference"))
			{
				string inc = (string)pr.Attribute("Include");
				long? prid = null;
				FileInfo incfile = null;
				string sdk = null;
				if (projdata.File != null)
				{
					string incname = Path.Combine(projdata.File.DirectoryName, inc);
					var testfile = new FileInfo(incname);
					if (testfile.Exists)
					{
						incfile = testfile;
						prid = Hash(testfile.FullName.ToUpperInvariant());
						sdk = GetSdk(incfile);
					}
				}
				prid ??= Hash(inc);     // Fallback hash of the raw Include string
				pridlist.Add(prid.Value);
				if (!projrefDict!.ContainsKey(prid.Value))
				{
					var prdata = new ProjectRefData(prid.Value, null, inc)
					{
						IncFile = incfile,
						Sdk = sdk
					};
					projrefDict[prid.Value] = prdata;
				}
			}
			projdata.ProjRefIds = pridlist.ToArray();
		}

		/// <summary>
		/// <para>
		/// Parses the values out of an assembly long name string like the following sample.
		/// </para>
		/// <para>
		/// <code>SecTiers.Entities, Version=1.0.0.0, Culture=neutral, PublicKeyToken=df37a9299e8b2f42, processorArchitecture=MSIL</code>
		/// </para>
		/// </summary>
		static string SplitAsmVersion(string value, out Version version, out string culture, out long? publicKeyToken, out string processorArchitecture)
		{
			string name = value.Split(',').First();
			string[] vals = Regex.Matches(value, @"\w+=(.+?),").Cast<Match>().Select(r => Reduce(r.Groups[1].Value)).ToArray();
			version = SafeVer(vals.ElementAtOrDefault(0));
			culture = vals.ElementAtOrDefault(1);
			string stoken = vals.ElementAtOrDefault(2);
			if (Regex.IsMatch(stoken ?? "", @"^[0-9a-fA-F]{1,16}$"))
			{
				publicKeyToken = stoken == null ? (long?)null : Convert.ToInt64(stoken, 16);
			}
			else
			{
				publicKeyToken = null;
			}
			processorArchitecture = vals.ElementAtOrDefault(3);
			return name;
		}

		public static Version SafeVer(string value)
		{
			if (value == null) return null;
			string[] parts = value.Split('.');
			return new Version(
				int.TryParse(parts[0], out int i) ? i : 0,
				int.TryParse(parts.ElementAtOrDefault(1), out i) ? i : 0,
				int.TryParse(parts.ElementAtOrDefault(2), out i) ? i : 0,
				int.TryParse(parts.ElementAtOrDefault(3), out i) ? i : 0
			);
		}

		static string Reduce(string value) => string.IsNullOrEmpty(value) ? null : value;

		/// <summary>
		/// This library used to accidentally have a dependency on the single external package
		/// System.IO.Hashing, which is overkill just for a single usage inside the solution scanner.
		/// To remove that single dependency, the hash algorithm was replaced with a simple algorithm
		/// that seems to be quite reliable and collision resistant.
		/// See: https://www.orthogonal.com.au/blog/20160706-windows-universal-string-gethashcode.html
		/// </summary>
		static long Hash(string value)
		{
			ulong hash = 14695981039346656037UL;
			for (int i = 0; i < value.Length; i++)
			{
				hash ^= value[i];
				hash *= 1099511628211UL;
				hash = (2770643476691UL * hash) + 4354685564936844689UL;
			}
			return (long)hash;
		}

		void Send(string message) => _progress?.Report($"{DateTime.Now:HH:mm:ss.fff} {Environment.CurrentManagedThreadId,2} {message}");

		//static string Chopver(string version)
		//{
		//	if (version == null) return null;
		//	while (version.EndsWith(".0"))
		//	{
		//		version = version.Substring(0, version.Length - 2);
		//	}
		//	return version;
		//}
	}
}
