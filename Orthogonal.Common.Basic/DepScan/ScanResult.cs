using System;
using System.Diagnostics;
using System.Linq;

namespace Orthogonal.Common.Basic.DepScan
{
	/// <summary>
	/// Results from the <see cref="Scanner.ScanAsync(System.Threading.CancellationToken?, string[])"/> method call.
	/// </summary>
	public sealed class ScanResult
	{
		/// <summary>
		/// Constructs a <c>ScanResult</c> with scan result values.
		/// </summary>
		/// <param name="solutions">An array of scanned solutions.</param>
		/// <param name="projects">An arra of scanned projects.</param>
		/// <param name="references">An array of library references.</param>
		/// <param name="projectRefs">An array of project references.</param>
		/// <param name="elapsed">Scanning elapsed time.</param>
		/// <param name="errors">An array of error messages encountered during scanning.</param>
		public ScanResult(SolutionData[] solutions, ProjectData[] projects, ReferenceData[] references, ProjectRefData[] projectRefs, TimeSpan elapsed, string[] errors)
		{
			Solutions = solutions;
			Projects = projects;
			References = references;
			ProjectRefs = projectRefs;
			Elapsed = elapsed;
			Errors = errors ?? Array.Empty<string>();
		}
		/// <summary>
		/// Ann array of information about each scanned solution.
		/// </summary>
		public SolutionData[] Solutions { get; }
		/// <summary>
		/// An array of information about each scanned project.
		/// </summary>
		public ProjectData[] Projects { get; }
		/// <summary>
		/// An array of information about each scanned library reference.
		/// </summary>
		public ReferenceData[] References { get; }
		/// <summary>
		/// An array of information about each scanned project reference.
		/// </summary>
		public ProjectRefData[] ProjectRefs { get; }
		/// <summary>
		/// Scan elapsed time.
		/// </summary>
		public TimeSpan Elapsed { get; }
		/// <summary>
		/// A non-null array of error messages encountered during scanning. If no errors were encountered, this array will be empty.
		/// </summary>
		public string[] Errors { get; }

		#region Dumping

		public void DumpTree()
		{
			foreach (var solution in Solutions.OrderBy(s => s.File.FullName.ToUpperInvariant()))
			{
				Trace.WriteLine($"{solution.Id:X16} {solution.File.FullName}");
				foreach (var project in Projects.Where(p => solution.ProjectIds.Contains(p.Id)).OrderBy(p => p.File?.FullName.ToUpperInvariant()))
				{
					string sdk = project.Sdk?.Split('.').Last() ?? ".NET";
					Trace.WriteLine($"|  {project.Id:X16} {sdk,6} {project.File?.FullName}");
					foreach (var pr in ProjectRefs.Where(x => project.ProjRefIds.Contains(x.Id)).OrderBy(pr => pr.DisplayName))
					{
						string name = pr.Name ?? "(NONAME)";
						if (pr.IncFile != null)
						{
							Trace.WriteLine($"|  |  PRJREF {pr.Id:X16} {name} \u25b6 {pr.IncFile.FullName}");
						}
						else
						{
							Trace.WriteLine($"|  |  PRJREF {pr.Id:X16} {name} • {pr.Include}");
						}
					}
					foreach (var reference in References.Where(r => project.ReferenceIds.Contains(r.Id)).OrderBy(r => r.Name.ToUpperInvariant()))
					{
						Trace.WriteLine($"|  |  LIBREF {reference.Id:X16} {reference.DisplayName}");
					}
				}
			}
		}

		public void DumpSolutions()
		{
			foreach (var solution in Solutions.OrderBy(s => s.File.FullName.ToUpperInvariant()))
			{
				Trace.WriteLine($"SOLUTION {solution.Id:X16} {solution.File.FullName}");
			}
		}

		public void DumpProjects()
		{
			foreach (var proj in Projects.OrderBy(p => p.File?.FullName.ToUpperInvariant()))
			{
				string sdk = proj.Sdk?.Split('.').Last() ?? ".NET";
				Trace.WriteLine($"PROJECT {proj.Id:X16} {sdk,6} {proj.File?.FullName}");
			}
		}

		public void DumpReferences()
		{
			foreach (var r in References.OrderBy(r => r.Name.ToUpperInvariant()))
			{
				string line = $"{r.Id:X16} {r.Name}";
				if (r.Version != null) line += $" • {r.Version}";
				if (r.Culture != null && r.Culture != "neutral") line += $" • {r.Culture}";
				if (r.PublicKeyToken != null) line += $" • {r.PublicKeyToken:X16}";
				if (r.ProcessorArchitecture != null && r.ProcessorArchitecture != "MSIL") line += $" • {r.ProcessorArchitecture}";
				Trace.WriteLine($"REFERENCE {line}");
			}
		}

		public void DumpProjectReferences()
		{
			foreach (var pr in ProjectRefs)
			{
				string name = pr.Name ?? "(NONAME)";
				if (pr.IncFile != null)
				{
					Trace.WriteLine($"PROJREF {pr.Id:X16} {name} \u25b6 {pr.IncFile.FullName}");
				}
				else
				{
					Trace.WriteLine($"PROJREF {pr.Id:X16} {name} • (NOFILE) -> {pr.Include}");
				}
			}
		}

		#endregion
	}
}
