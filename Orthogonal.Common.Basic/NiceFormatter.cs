using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A static class of extension methods that convert a variety of types into "nicely" formatted strings.
	/// </summary>
	/// <example>
	/// <para>
	/// Some of the most useful extension methods can "tablize" a set of objects into a mock table composed of box characters.
	/// A typical set of output lines would have the following format.
	/// </para>
	/// <code title="Sample 'Nice' Format">
	/// ┌─────────────┬─────┬─────────────────┐
	/// │ Name        │ Id  │ Description     │
	/// │ Atticus     │ 1   │ The first item  │
	/// │ Demetrius   │ 2   │ The second item │
	/// └─────────────┴─────┴─────────────────┘
	/// </code>
	/// </example>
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
		/// <example>
		/// <code language="cs">
		/// var list = Process.GetProcesses().Take(5).Select(p => new { p.ProcessName, p.Id, p.WorkingSet64, p.BasePriority });
		/// string[] lines = NiceFormatter.TablizeObjects(list).ToArray();
		/// foreach (var line in lines) Console.WriteLine(line);
		/// </code>
		/// <code title="Output Lines">
		/// ┌─────────────┬─────┬──────────────┬──────────────┐
		/// │ ProcessName │ Id  │ WorkingSet64 │ BasePriority │
		/// │ Idle        │ 0   │ 8192         │ 0            │
		/// │ System      │ 4   │ 3895296      │ 8            │
		/// │ Registry    │ 124 │ 70713344     │ 8            │
		/// │ smss        │ 480 │ 544768       │ 11           │
		/// │ csrss       │ 616 │ 4100096      │ 13           │
		/// │ wininit     │ 704 │ 4116480      │ 13           │
		/// └─────────────┴─────┴──────────────┴──────────────┘
		/// </code>
		/// </example>
		public static IEnumerable<string> Tablize(this IEnumerable<object> source, int? maxColLen = null, int? maxRows = null)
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
				var joinlines = source.Select(s => props.Select(p => TablizeObj(p.GetValue(s)))).Select(x => string.Join("\t", x));
				var lines = new string[] { headline }.Concat(joinlines);
				foreach (var line in TablizeTsv(lines, maxColLen, maxRows)) yield return line;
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
		/// <example>
		/// <code language="cs">
		/// string[] tsv = new string[]
		/// {
		///		"Planet\tOrbit\tDiameter\tGravity",
		/// 	"Mercury\t57.9\t4878\t0.38",
		/// 	"Venus\t108.2\t12104\t0.9",
		/// 	"Earth\t149.6\t12756\t1.0",
		/// 	"Mars\t227.9\t6794\t0.38"
		/// };
		/// lines = NiceFormatter.TablizeTsvLines(tsv).ToArray();
		/// foreach (var line in lines) Console.WriteLine(line);
		/// </code>
		/// <code title="Output Lines">
		/// ┌─────────┬───────┬──────────┬─────────┐
		/// │ Planet  │ Orbit │ Diameter │ Gravity │
		/// │ Mercury │ 57.9  │ 4878     │ 0.38    │
		/// │ Venus   │ 108.2 │ 12104    │ 0.9     │
		/// │ Earth   │ 149.6 │ 12756    │ 1.0     │
		/// │ Mars    │ 227.9 │ 6794     │ 0.38    │
		/// └─────────┴───────┴──────────┴─────────┘
		/// </code>
		/// </example>
		public static IEnumerable<string> TablizeTsv(this IEnumerable<string> tabJoinedLines, int? maxColLen = null, int? maxRows = null)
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

		/// <summary>
		/// Converts a buffer into a nicely formatted string where leading and trailing bytes of a maximum length are
		/// displayed, but excess middle bytes are replaced with a count placeholder. It therefore displays a <i>sample</i>
		/// of a buffer of arbitrary length. The middle truncation is skipped if it is less than 8 bytes long.
		/// </summary>
		/// <param name="buffer">The buffer to nicely format as a sample.</param>
		/// <param name="sampleLength">The length of the leading and trailing bytes to be shown as a sample of the buffer.</param>
		/// <returns>A string representation sample of a buffer.</returns>
		/// <example>
		/// <code>
		/// // Buffer summary with 8 bytes leading and trailing displayed
		/// var buff = new byte[28];
		/// string summary = buff.BufferSample(8);
		/// Console.WriteLine(summary);
		/// // &lt;20&gt;0000000000000000…◄12►…0000000000000000
		/// </code>
		/// </example>
		public static string Sample(this byte[] buffer, int sampleLength = 32)
		{
			if (sampleLength < 1) throw new ArgumentOutOfRangeException(nameof(sampleLength), "Length must be greater than zero");
			if (buffer == null) return null;
			int gaplen = buffer.Length - (2 * sampleLength);
			if (gaplen < 8)
			{
				// There will never be a truncated middle less than 8 bytes long
				return string.Format("<{0}>{1}", buffer.Length, BitConverter.ToString(buffer).Replace("-", ""));
			}
			string s1 = BitConverter.ToString(buffer.Take(sampleLength).ToArray()).Replace("-", "");
			string s2 = $"\u2026\u25c4{gaplen}\u25ba\u2026";
			string s3 = BitConverter.ToString(buffer.Skip(buffer.Length - sampleLength).ToArray()).Replace("-", "");
			return $"<{buffer.Length}>{s1}{s2}{s3}";
		}

		/// <summary>
		/// Converts an Int32 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 32 bits.</returns>
		public static string Bits(this int value) => Bits((uint)value);

		/// <summary>
		/// Converts a UInt32 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 32 bits.</returns>
		[CLSCompliant(false)]
		public static string Bits(this uint value)
		{
			string s = Convert.ToString(value, 2).PadLeft(32, '0');
			s = s.Insert(8, "-");
			s = s.Insert(17, "-");
			s = s.Insert(26, "-");
			return s;
		}

		/// <summary>
		/// Converts an Int64 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 64 bits.</returns>
		public static string Bits(this long value) => Bits((ulong)value);

		/// <summary>
		/// Converts a UInt64 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 64 bits.</returns>
		[CLSCompliant(false)]
		public static string Bits(this ulong value)
		{
			var s = new StringBuilder(71);
			ulong mask = 0x8000000000000000UL;
			for (int i = 0; i < 64; i++)
			{
				if (i > 0 && (i % 8) == 0) s.Append("-");
				s.Append((value & mask) != 0 ? "1" : "0");
				mask >>= 1;
			}
			return s.ToString();
		}

		/// <summary>
		/// Converts any object into a string format that is suitable for display in a mock table cell.
		/// </summary>
		static string TablizeObj(object value)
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
