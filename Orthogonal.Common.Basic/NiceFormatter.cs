using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A static class of extension methods that convert a variety of types into "nicely" formatted strings.
	/// Integers can be formatted as bit strings. A byte array can be formatted with the middle truncated.
	/// Tab separated lines or arrays of objects can be formatted as tables made out of box characters.
	/// </summary>
	public static class NiceFormatter
	{
		#region Tablize

		/// <summary>
		/// Converts an enumerable set of objects (of the same type) into a mock table of rows and columns formatted using ASCII
		/// box characters. Each property in the incoming object type becomes a column of the mock table. The first row of the
		/// mock table is a header row containing the column property names.
		/// </summary>
		/// <param name="source">An enumerable set of objects which must be the same Type.</param>
		/// <param name="maxColLen">Optional maximum length of text in each mock column.</param>
		/// <param name="maxRows">Optional maximum number of mock rows to process.</param>
		/// <returns>An enumerable set of text lines that display as a mock table using box ASCII characters.
		/// Control characters in the displayed values are replaced with a small box U+25AB.</returns>
		/// <example>
		/// <code language="cs">
		/// var list = Process.GetProcesses().Take(5).Select(p => new { p.ProcessName, p.Id, p.WorkingSet64, p.BasePriority });
		/// string[] lines = NiceFormatter.Tablize(list).ToArray();
		/// foreach (var line in lines) Console.WriteLine(line);
		/// </code>
		/// <code title="Output Lines">
		/// ┌─────────────┬─────┬──────────────┬──────────────┐
		/// │ ProcessName │ Id  │ WorkingSet64 │ BasePriority │
		/// ├─────────────┼─────┼──────────────┼──────────────┤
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
				var joinlines = source.Select(s => props.Select(p => TablizeObj(p.GetValue(s), maxColLen))).Select(x => string.Join("\t", x));
				var lines = new string[] { headline }.Concat(joinlines);
				foreach (var line in TablizeTsv(lines, maxColLen, maxRows)) yield return line;
			}
		}

		/// <summary>
		/// Converts DataTable rows into a mock display table of rows and columns formatted using ASCII
		/// box characters. For more information see the <see cref="Tablize(IEnumerable{object}, int?, int?)"/>
		/// and <see cref="TablizeObj(object, int?)"/> methods.
		/// </summary>
		/// <param name="table">The <see cref="DataTable"/> to format and display.</param>
		/// <param name="maxColLen">Optional maximum length of text in each mock column.</param>
		/// <param name="maxRows">Optional maximum number of mock rows to process.</param>
		/// <returns>An enumerable set of text lines that display as a mock table using box ASCII characters.
		/// Control characters in the displayed values are replaced with a small box U+25AB.</returns>
		public static IEnumerable<string> TablizeAdoTable(DataTable table, int? maxColLen = null, int? maxRows = null)
		{
			string headline = string.Join("\t", table.Columns.Cast<DataColumn>().Select(c => c.ColumnName));
			IEnumerable<string> rowslines = table.Rows.Cast<DataRow>()
				.Select(r => string.Join("\t", r.ItemArray.Select(x => x?.ToString().Replace("\t", "\\t"))));
			return TablizeTsv(
				new string[] { headline }.Concat(rowslines),
				maxColLen,
				maxRows
			);
		}

		/// <summary>
		/// Converts an enumerable set of TSV (tab separated values) formatted lines into a mock table of rows and columns formatting using ASCII
		/// box characters. Each input line is expected to contain the same number of tab separated values.
		/// </summary>
		/// <param name="tabJoinedLines">An enumerable set of lines in TSV convention format.</param>
		/// <param name="maxColLen">Optional maximum length of text in each mock column.</param>
		/// <param name="maxRows">Optional maximum number of mock rows to process.</param>
		/// <returns>An enumerable set of text lines that display as a mock table using box ASCII characters.
		/// Control characters in the displayed values are replaced with a small box U+25AB.</returns>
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
		/// lines = NiceFormatter.TablizeTsv(tsv).ToArray();
		/// foreach (var line in lines) Console.WriteLine(line);
		/// </code>
		/// <code title="Output Lines">
		/// ┌─────────┬───────┬──────────┬─────────┐
		/// │ Planet  │ Orbit │ Diameter │ Gravity │
		/// ├─────────┼───────┼──────────┼─────────┤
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

				// Top table+heading border
				string[] colseps = lens.Select(l => Math.Min(l, maxColLen ?? int.MaxValue)).Select(l => new string('─', l + 2)).ToArray();
				string headline = string.Join("┬", colseps);
				yield return "┌" + headline + "┐";

				// Mock rows
				foreach (var tup in tabJoinedLines.Select((r, i) => new { i, r }).Take(maxRows ?? int.MaxValue))
				{
					string[] tokens = tup.r.Split('\t');
					string[] parts = tokens.Select((t, i) => Trunc(Esc(t).PadRight(lens[i]), maxColLen)).ToArray();
					string pretty = "│ " + string.Join(" │ ", parts) + " │";
					yield return pretty;
					if (tup.i == 0)
					{
						// Lower heading border
						headline = string.Join("┼", colseps);
						yield return "├" + headline + "┤";
					}
				}

				// Bottom table border
				string endline = string.Join("┴", colseps);
				yield return "└" + endline + "┘";
			}
		}

		#endregion

		#region Sample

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
		/// // Buffer sample with 8 bytes leading and trailing bytes displayed
		/// var buff = new byte[1000];
		/// string sample = buff.Sample(8);
		/// Console.WriteLine(sample);
		/// // Produces&#x2026;
		/// // &lt;1000&gt;0000000000000000…◄984►…0000000000000000
		/// </code>
		/// </example>
		/// /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="sampleLength"/> is less than one.</exception>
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
		/// Converts a string into a nicely formatted string whre leading and trailing characters of a maximum length
		/// are displayed, but excess middle charactes are replaced with a count placeholder. It therefore displays a
		/// <i>sample</i> of a string of arbitrary length. The middle truncation is skipped if it is less than 8 characters long.
		/// </summary>
		/// <param name="value">The value to nicely format as a sample.</param>
		/// <param name="sampleLength">The length of the leading and trailing charcters to be shown as a sample of the string.
		/// Default is 40.</param>
		/// <returns>A nicely formatted sample of the input string.</returns>
		/// <example>
		/// <code>
		/// // String sample with 10 leading and trailing characters displayed
		/// const string Lorem = "Lorem ipsum dolor sit amet, consectetur adipiscing elit.";
		/// string sample = Lorem.Sample(20);
		/// Console.WriteLine(sample);
		/// // Produces&#x2026;
		/// // Lorem ipsum dolor si…◄16►…tur adipiscing elit.
		/// </code>
		/// </example>
		/// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="sampleLength"/> is less than one.</exception>
		public static string Sample(this string value, int sampleLength = 40)
		{
			if (sampleLength < 1) throw new ArgumentOutOfRangeException(nameof(sampleLength), "Length must be greater than zero");
			if (value == null) return null;
			int gaplen = value.Length - (2 * sampleLength);
			if (gaplen < 8)
			{
				// There will never be a truncated middle less than 8 bytes long
				return value;
			}
			string s1 = value.Substring(0, sampleLength);
			string s2 = $"\u2026\u25c4{gaplen}\u25ba\u2026";
			string s3 = value.Substring(value.Length - sampleLength); //BitConverter.ToString(buffer.Skip(buffer.Length - sampleLength).ToArray()).Replace("-", "");
			return $"{s1}{s2}{s3}";
		}

		#endregion

		#region Bits

		/// <summary>
		/// Converts an Int32 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 32 bits.</returns>
		/// <example>
		/// <code>
		/// int i = -123456789;
		/// Console.WriteLine(i.Bits());
		/// // Produces&#x2026;
		/// // 11111000-10100100-00110010-11101011
		/// </code>
		/// </example>
		public static string Bits(this int value) => Bits((uint)value);

		/// <summary>
		/// Converts a UInt32 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 32 bits.</returns>
		/// <example>
		/// <code>
		/// uint i = 123456789;
		/// Console.WriteLine(i.Bits());
		/// // Produces&#x2026;
		/// // 00000111-01011011-11001101-00010101
		/// </code>
		/// </example>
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
		/// <example>
		/// <code>
		/// long n = -123456789012345;
		/// Console.WriteLine(n.Bits());
		/// // Produces&#x2026;
		/// // 11111111-11111111-10001111-10110111-01111001-11110010-00100000-10000111
		/// </code>
		/// </example>
		public static string Bits(this long value) => Bits((ulong)value);

		/// <summary>
		/// Converts a UInt64 into a string of bits separated into byte groups.
		/// </summary>
		/// <param name="value">The value to convert to a bit string.</param>
		/// <returns>A string representing 64 bits.</returns>
		/// <example>
		/// <code>
		/// ulong u = 123456789012345;
		/// Console.WriteLine(u.Bits());
		/// // Produces&#x2026;
		/// // 00000000-00000000-01110000-01001000-10000110-00001101-11011111-01111001
		/// </code>
		/// </example>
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

		#endregion

		#region Private

		/// <summary>
		/// Converts any object into a string format that is suitable for display in a mock table cell.
		/// </summary>
		static string TablizeObj(object value, int? maxColLen)
		{
			if (value == null) return null;
			string s = value.ToString();
			if (value is byte[] buff)
			{
				s = BitConverter.ToString(buff).Replace("-", "");
			}
			else if (value is Array arr)
			{
				if (arr.Rank == 1)
				{
					object[] vals = Enumerable.Range(0, arr.Length).Select(i => arr.GetValue(i)).ToArray();
					s = string.Join(",", vals.Select(v => Esc(v?.ToString())));
				}
				else
				{
					s = $"«Rank{arr.Rank}»";
				}
			}
			if (s.Length > maxColLen)
			{
				s = s.Substring(0, maxColLen.Value);
			}
			return s.Replace("\t", "\u25ab");
		}

		static string Esc(string s) => Regex.Replace(s, "[\x00-\x1f]", "\u25ab");

		static string Trunc(string s, int? maxlen) => s?.Length > maxlen ? s.Substring(0, maxlen.Value) : s;
	}

	#endregion
}
