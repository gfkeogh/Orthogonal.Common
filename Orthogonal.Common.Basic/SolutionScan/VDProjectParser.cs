using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Orthogonal.Common.Basic.SolutionScan
{
	/// <summary>
	/// A static utility class that processes Visual Studio installer project (*.vdproj) files.
	/// It can convert a vdproj file to an XML element for the convienence of analysis tools.
	/// </summary>
	[Description("This is an experimental class")]
	public static class VDProjectParser
	{
		/// <summary>
		/// Parses the contents of a <c>vdproj</c> file and converts it to an XElement fragment.
		/// </summary>
		/// <param name="vdProjectFilename">Name of the file to parse.</param>
		/// <returns>An XElement fragment representing the structure and contents of the <c>vdproj</c> file.</returns>
		public static XElement LoadAsXml(string vdProjectFilename)
		{
			var fi = new FileInfo(vdProjectFilename);
			using (var reader = new StreamReader(fi.FullName))
			{
				var stack = new Stack<XElement>();
				var root = new XElement("File",
					new XAttribute("Name", fi.FullName),
					new XAttribute("CreatedUtc", fi.CreationTimeUtc),
					new XAttribute("ModifiedUtc", fi.LastWriteTimeUtc),
					new XAttribute("Machine", Environment.MachineName)
				);
				stack.Push(root);
				XElement head = root;
				string line = reader.ReadLine();
				while (line != null)
				{
					if (Regex.IsMatch(line, @"^\s*}"))
					{
						// A close brace pops the stack back a level
						stack.Pop();
						head = stack.First();
					}
					else
					{
						Match m = Regex.Match(line, @"\x22(\w+)\x22 = \x22(.+)\x22");
						if (m.Success)
						{
							// A key = value is added to the current stack head node
							string name = m.Groups[1].Value;
							string val = m.Groups[2].Value;
							var elem = new XElement(name, val);
							head.Add(elem);
						}
						else
						{
							// Otherwise we must be pushing a new head node onto the stack.
							// HACK: If the name is a simple alphanum string then it's used as the node name, otherwise use a fake <node> with the strange name as a data attribute.
							string rawname = Regex.Match(line, @"^\s*\x22(.+)\x22\s*$").Groups[1].Value;
							XElement elem = Regex.IsMatch(rawname, @"^\w+$") ?
								new XElement(rawname) :
								new XElement("node", new XAttribute("data", rawname));
							head.Add(elem);
							stack.Push(elem);
							head = elem;
							reader.ReadLine();  // Eat the opening brace
						}
					}
					line = reader.ReadLine();
				}
				return root;
			}
		}
	}
}
