using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A combinable enumerated value specifying if binary output files from projects will be inspected
	/// for more detailed scan information from PE headers or .NET Assembly metadata.
	/// </summary>
	[Flags]
	public enum BinaryInspectType
	{
		/// <summary>
		/// Project binary output files are not inspected.
		/// </summary>
		None = 0,
		/// <summary>
		/// Project binary output files have PE header information extracted using the <see cref="FileVersionInfo"/> class.
		/// </summary>
		FileVersionInfo = 1,
		/// <summary>
		/// Project binary output files are loaded into the reflection only context to extract .NET Assembly attributes.
		/// </summary>
		AssemblyLoad = 2,
		/// <summary>
		/// Extract all possible information from project binary output files.
		/// </summary>
		All = FileVersionInfo | AssemblyLoad
	}

	/// <summary>
	/// Use the <see cref="SolutionScanner"/> class instead -- A static utility class that recursively scans a
	/// folder for Visual Studio C# project files and extracts summary information. It can optionally extract
	/// extra information from the binary output files.
	/// </summary>
	[Obsolete("Use the SolutionScanner class instead for more detailed and accurate results.")]
	public static class VSProjectScanner
	{
		/// <summary>
		/// Scans for Visual Studio <c>csproj</c> files and parses their contents. Binary project output files can optionally
		/// be inspected to extract extra information.
		/// </summary>
		/// <param name="rootScanFolderName">The name of the root folder to scan.</param>
		/// <param name="binaryInspect">A combinable enumerated value specifying how agressively the scan analyses binary output files.</param>
		/// <param name="ignores">An optional array of strings that will cause any scanned files to be ignored
		/// if any part of their fully qualified name contains any of the strings (case insensitive).</param>
		/// <returns>An enumerable set of <c>ProjectInfo</c> class instances, each one representing the parsing
		/// of one project file (and optionally it's primary binary output file).</returns>
		/// <para>Callers in multi-threaded hosting environments may want to run this method on a worker thread.</para>
		public static IEnumerable<ProjectInfo> Scan(string rootScanFolderName, BinaryInspectType binaryInspect = BinaryInspectType.None, string[] ignores = null)
		{
			var scanRoot = new DirectoryInfo(rootScanFolderName);
			ignores = ignores ?? new string[0];
			var ecomp = new ElemComparer();
			var csquery = scanRoot.EnumerateFiles("*.csproj", SearchOption.AllDirectories).Where(r => !ignores.Any(x => Regex.IsMatch(r.FullName, Regex.Escape(x), RegexOptions.IgnoreCase)));
			foreach (FileInfo projfile in csquery)
			{
				var pi = new ProjectInfo
				{
					ProjectFile = projfile.FullName.Substring(scanRoot.FullName.Length + 1),
					CreatedUtc = projfile.CreationTimeUtc,
					ModifiedUtc = projfile.LastWriteTimeUtc
				};
				// Assume the project's parent solution file is the first SLN file
				// found when looking back up the parent folders as far as the root.
				FileInfo slnfile = null;
				DirectoryInfo slndir = projfile.Directory;
				while (slnfile == null)
				{
					slnfile = slndir.EnumerateFiles("*.sln").FirstOrDefault();
					if (slnfile == null)
					{
						slndir = slndir.Parent;
						if (slndir.FullName.Length < scanRoot.FullName.Length) break;
					}
				}
				pi.SolutionFile = slnfile?.FullName.Substring(scanRoot.FullName.Length + 1);

				var doc = XDocument.Load(projfile.FullName);
				XNamespace ns = doc.Root.GetDefaultNamespace();
				if (doc.Root.Name != ns + "Project")
				{
					// Some weird vcpkg projects start with <VisualStudioProject>
					continue;
				}
				pi.Sdk = (string)doc.Root.Attribute("Sdk");
				if (pi.Sdk != null)
				{
					pi.ToolsVer = (string)doc.Root.Attribute("ToolsVersion");
				}
				else
				{
					// This strange case was found in a VSIX project
					var imp = doc.Root.Element("Import");
					if (imp != null)
					{
						pi.Sdk = (string)imp.Attribute("Sdk");
					}
				}
				Dictionary<string, string> pgmap;
				if (pi.Sdk == null)
				{
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					// This is a traditional format CSPROJ file
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					string[] allrefs = doc.Root.Descendants(ns + "Reference").Select(r => (string)r.Attribute("Include")).ToArray();
					pi.RefWinForms = allrefs.Contains("System.Windows.Forms");
					pi.RefWPF = allrefs.Contains("WindowsBase") && allrefs.Contains("PresentationCore") && allrefs.Contains("PresentationFramework");
					pi.RefLog4 = allrefs.Any(a => a.StartsWith("log4net"));
					pi.RefMSTest = allrefs.Any(a => a.StartsWith("Microsoft.VisualStudio.Test", StringComparison.OrdinalIgnoreCase));
					pi.RefNUnit = allrefs.Any(a => a.StartsWith("nunit.", StringComparison.OrdinalIgnoreCase));
					XElement[] elems = doc.Root.Elements(ns + "PropertyGroup").Where(pg => (string)pg.Attribute("Condition") == null).SelectMany(r => r.Elements()).OrderBy(e => e.Name.LocalName).ToArray();
					pgmap = elems.Distinct(ecomp).ToDictionary(e => e.Name.LocalName, e => (string)e);
					pi.IsAspNet = pgmap.Keys.Any(k => k.StartsWith("IIS") || k == "UseIISExpress");
					pi.Framework = pgmap.FirstOrDefault(p => p.Key == "TargetFrameworkVersion").Value;
					pi.AssemblyName = pgmap["AssemblyName"];
					pi.OutputType = pgmap["OutputType"];
					if (binaryInspect != BinaryInspectType.None)
					{
						string outext = pi.OutputType == "Library" ? ".dll" : ".exe";
						string outname = pi.AssemblyName + outext;
						string outfile = projfile.Directory.EnumerateFiles(pi.AssemblyName + ".*", SearchOption.AllDirectories).FirstOrDefault(f => string.Compare(f.Name, outname, true) == 0)?.FullName;
						if (outfile != null)
						{
							pi.OutputFile = outfile.Substring(scanRoot.FullName.Length + 1);
							var of = new FileInfo(outfile);
							if (of.Exists)
							{
								try
								{
									if ((binaryInspect & BinaryInspectType.FileVersionInfo) != 0)
									{
										// Extract the binary PE header information
										var fvi = FileVersionInfo.GetVersionInfo(of.FullName);
										pi.FviFileVersion = fvi.FileVersion;
										pi.FviInformationVersion = fvi.ProductVersion;
										pi.FviTrademark = fvi.LegalTrademarks;
										pi.FviCompany = fvi.CompanyName;
										pi.FviLanguage = fvi.Language;
										pi.FviCopyright = fvi.LegalCopyright;
										pi.FviComment = fvi.Comments;
									}
									if ((binaryInspect & BinaryInspectType.AssemblyLoad) != 0)
									{
										// Try to extract the .NET Assembly attributes
										var an = AssemblyName.GetAssemblyName(of.FullName);
										pi.AsmFullName = an.FullName;
										pi.AsmVersion = an.Version.ToString();
										pi.AsmCulture = an.CultureInfo.Name.Length == 0 ? null : an.CultureInfo.Name;
										pi.AsmProcessor = an.ProcessorArchitecture.ToString();
										byte[] token = an.GetPublicKeyToken();
										pi.AsmToken = token == null ? null : BitConverter.ToString(token).Replace("-", "");
									}
								}
								catch (Exception ex)
								{
									pi.AsmError = ex.Message;
								}
							}
						}
					}
				}
				else
				{
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					// This is a new SDK format CSPROJ file
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					pgmap = doc.Root.Elements("PropertyGroup").SelectMany(r => r.Elements()).Distinct(ecomp).ToDictionary(e => e.Name.LocalName, e => (string)e);
					pi.Framework = pgmap.TryGetValue("TargetFramework", out string s) ? s : null; //pgmap.ContainsKey("TargetFramework") ? pgmap["TargetFramework"] : pgmap.ContainsKey("TargetFrameworks") ? pgmap["TargetFrameworks"] : null;
					if (pi.Framework == null)
					{
						pi.Framework = pgmap.TryGetValue("TargetFrameworks", out s) ? s : null;
					}
					pi.AssemblyName = pgmap.TryGetValue("AssemblyName", out s) ? s : null;
					pi.AsmVersion = pgmap.TryGetValue("Version", out s) ? s : null;
					pi.FviFileVersion = pgmap.TryGetValue("FileVersion", out s) ? s : null;
					pi.OutputType = pgmap.TryGetValue("OutputType", out s) ? s : "Library";
					pi.RefWPF = pgmap.TryGetValue("UseWPF", out s) ? bool.Parse(s) : (bool?)null;
					pi.RefWinForms = pgmap.TryGetValue("UseWindowsForms", out s) ? bool.Parse(s) : (bool?)null;
					if (pgmap.ContainsKey("AspNetCoreHostingModel") || pi.Sdk.EndsWith(".Web"))
					{
						pi.IsAspNet = true;
					}
					pi.Authors = pgmap.TryGetValue("Authors", out s) ? s : null;
					pi.Product = pgmap.TryGetValue("Product", out s) ? s : null;
					pi.Company = pgmap.TryGetValue("Company", out s) ? s : null;
					pi.Description = pgmap.TryGetValue("Description", out s) ? s : null;
					pi.Copyright = pgmap.TryGetValue("Copyright", out s) ? s : null;

					string[] packrefs = doc.Root.Descendants("PackageReference").Select(e => (string)e.Attribute("Include")).ToArray();
					pi.RefMSTest = packrefs.Any(r => r.StartsWith("MSTest.Test", StringComparison.OrdinalIgnoreCase));
					pi.RefNUnit = packrefs.Any(r => r.ToUpper().Contains("NUNIT"));
					pi.RefLog4 = packrefs.Any(r => r.ToUpper().Contains("log4"));
					//pi.RefLog4gmap.Co
				}
				yield return pi;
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

	/// <summary>
	/// This class encapsulates the results of scanning one VS project file.
	/// </summary>
	public sealed class ProjectInfo
	{
		public string SolutionFile { get; set; }
		public string ProjectFile { get; set; }
		public DateTime CreatedUtc { get; set; }
		public DateTime ModifiedUtc { get; set; }
		public string Sdk { get; set; }
		public string ToolsVer { get; set; }
		public string AssemblyName { get; set; }
		public string Framework { get; set; }
		public string OutputType { get; set; }
		public string OutputFile { get; set; }
		public string Authors { get; set; }
		public string Product { get; set; }
		public string Company { get; set; }
		public string Description { get; set; }
		public string Copyright { get; set; }
		public string AsmFullName { get; set; }
		public string AsmVersion { get; set; }
		public string AsmCulture { get; set; }
		public string AsmToken { get; set; }
		public string AsmProcessor { get; set; }
		public string AsmError { get; set; }
		public string FviFileVersion { get; set; }
		public string FviInformationVersion { get; set; }
		public string FviTrademark { get; set; }
		public string FviCompany { get; set; }
		public string FviLanguage { get; set; }
		public string FviCopyright { get; set; }
		public string FviComment { get; set; }
		public bool? RefWPF { get; set; }
		public bool? RefWinForms { get; set; }
		public bool? IsAspNet { get; set; }
		public bool? RefLog4 { get; set; }
		public bool? RefMSTest { get; set; }
		public bool? RefNUnit { get; set; }
	}

}
