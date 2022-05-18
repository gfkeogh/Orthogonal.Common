using System;
using System.Collections.Generic;
using System.Linq;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A class of miscellaneous methods that transform inputs into "nice" formats that are
	/// easy to read and can be useful when debugging.
	/// </summary>
	public static class NiceFormatter
	{
		/// <summary>
		/// Converts an enumerable set of objects (of the same type) into a mock table of rows and columns formatted using ASCII
		/// box characters. Each property in the incoming object type becomes a column of the mock table. The first row of the
		/// mock table is a header row containing the column property names.
		/// </summary>
		/// <param name="source">An enumerable set of objects which must be the same Type.</param>
		/// <param name="maxColLen">Optional maximum length of text in each mock column.</param>
		/// <param name="maxRows">Optional maximum number of mock rows to process.</param>
		/// <returns>An enumerable set of text lines that display as a mock table using box ASCII characters.</returns>
		public static IEnumerable<string> TablizeObjects(IEnumerable<object> source, int? maxColLen = null, int? maxRows = null)
		{
			if (source == null)
			{
				yield return "Tablize - NULL";
			}
			else if (!source.Any())
			{
				yield return $"Tablize - EMPTY";
			}
			else
			{
				Type t = source.First().GetType();
				var props = t.GetProperties();
				string[] colNames = props.Select(p => p.Name).ToArray();
				string headline = string.Join("\t", colNames);
				var joinlines = source.Select(s => props.Select(p => NiceObj(p.GetValue(s)))).Select(x => string.Join("\t", x));
				var lines = new string[] { headline }.Concat(joinlines);
				foreach (var line in TablizeTsvLines(lines, maxColLen, maxRows)) yield return line;
			}
		}

		/// <summary>
		/// Converts an enumerable set of TSV (tab separated values) formatted lines into a mock table of rows and columns formatting using ASCII
		/// box characters. Each input line is expected to contain the same number of tab separated values.
		/// </summary>
		/// <param name="tabJoinedLines">An enumerable set of lines in TSV convention format.</param>
		/// <param name="maxColLen">Optional maximum length of text in each mock column.</param>
		/// <param name="maxRows">Optional maximum number of mock rows to process.</param>
		/// <returns>An enumerable set of text lines that display as a mock table using box ASCII characters.</returns>
		public static IEnumerable<string> TablizeTsvLines(IEnumerable<string> tabJoinedLines, int? maxColLen = null, int? maxRows = null)
		{
			if (tabJoinedLines == null)
			{
				yield return "Tablize - NULL";
			}
			else if (!tabJoinedLines.Any())
			{
				yield return $"Tablize - EMPTY";
			}
			else
			{
				// Calculate max length of each column in all lines.
				int colCount = tabJoinedLines.First().Split('\t').Length;
				int[] lens = new int[colCount];
				foreach (string line in tabJoinedLines)
				{
					string[] tokens = line.Split('\t');
					foreach (var tup in tokens.Select((t, i) => new { t, i }))
					{
						if (tup.t.Length > lens[tup.i]) lens[tup.i] = tup.t.Length;
					}
				}

				// Top mock border
				string[] colseps = lens.Select(l => Math.Min(l, maxColLen ?? int.MaxValue)).Select(l => new string('─', l + 2)).ToArray();
				string topline = string.Join("┬", colseps);
				yield return "┌" + topline + "┐";

				// Mock rows
				foreach (string line in tabJoinedLines.Take(maxRows ?? int.MaxValue))
				{
					string[] tokens = line.Split('\t');
					string[] parts = tokens.Select((t, i) => Trunc(t.PadRight(lens[i]), maxColLen)).ToArray();
					string pretty = "│ " + string.Join(" │ ", parts) + " │";
					yield return pretty;
				}

				// Bottom mock border
				string endline = string.Join("┴", colseps);
				yield return "└" + endline + "┘";
			}
		}

		static string NiceObj(object value)
		{
			if (value == null) return null;
			if (value is Array arr && arr.Rank == 1)
			{
				object[] vals = Enumerable.Range(0, arr.Length).Select(i => arr.GetValue(i)).ToArray();
				return string.Join(",", vals.Select(v => Esc(v?.ToString())));
			}
			return Esc(value.ToString());
		}

		static string Esc(string s) => s?.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");

		static string Trunc(string s, int? maxlen) => s?.Length > maxlen ? s.Substring(0, maxlen.Value) : s;
	}
}
