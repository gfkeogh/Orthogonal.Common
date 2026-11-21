using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A very simple parser for an argument array that follows a popular modern convention where
	/// positional arguments preceed the first switch in the format <c>/name</c>. Each switch can have
	/// zero or more values that follow it in the format <c>/name value1 value2 ...</c> until the next
	/// switch or end of arguments is reached. Multiple switches of the same name have their values merged.
	/// The arguments are not validated during parsing with the current culture, they are just placed into
	/// arrays of the two argument types (Positional and Switch) and convenient methods are provided to query them.
	/// </summary>
	public class SimpleParse
	{
		static readonly Regex SwitchReg = new Regex(@"^/([+-]?)([a-zA-Z0-9]+|\?)$");

		/// <summary>
		/// Gets an array of positional argument strings.
		/// </summary>
		public string[] Positionals { get; private set; } = Array.Empty<string>();

		/// <summary>
		/// Gets an array of <see cref="Switch"/> class instances, each containing
		/// full information about each distinct switch argument.
		/// </summary>
		public Switch[] Switches { get; private set; } = Array.Empty<Switch>();

		/// <summary>
		/// A static factory method that performs simple parsing of an argument array and returns
		/// an instance of the <c>SimpleParse</c> class containing the parsing results.
		/// </summary>
		/// <param name="args">The string array to parse.</param>
		/// <returns>A <see cref="SimpleParse"/> class instance containing the parsing results.</returns>
		/// <remarks>Author's note: The actual parsing code is composed from some rather terse LINQ queries,
		/// so some concise comments and helpful source code formatting are applied to avoid revisit frustration.
		/// </remarks>
		public static SimpleParse Parse(params string[] args)
		{
			bool IsSwitch(string value) => SwitchReg.IsMatch(value) || value == "/?";
			var result = new SimpleParse();
			if (args == null) return result;
			result.Positionals = args.TakeWhile(a => !IsSwitch(a)).ToArray();
			// Create tuples of (arg,index) for all args
			var q1 = args.Select((a, i) => new { Arg = a, Ix = i });
			// Create tuples of (Match,index) for switch args
			var q2 = q1.Select(x => new { M = SwitchReg.Match(x.Arg), x.Ix }).Where(y => y.M.Success).ToArray();
			// Create  tuples of (Parity,Name,Values) for switch args
			var q3 = q2.Select((x, i) => new
			{
				Parity = x.M.Groups[1].Value == "+" ? true : x.M.Groups[1].Value == "-" ? false : (bool?)null,
				Name = x.M.Groups[2].Value,
				Values = args.Skip(x.Ix + 1).Take((q2.ElementAtOrDefault(i + 1)?.Ix ?? args.Length) - x.Ix - 1).ToArray()
			});
			// Merge all switches with the same name and concat their values.
			// Multiple switches may have conflicting parities, so the last one is used.
			result.Switches = q3.GroupBy(q => q.Name).Select(x => new Switch(
					x.Select(y => y.Parity).Last(),
					x.Key,
					x.SelectMany(y => y.Values).ToArray()
				)
			).ToArray();
			return result;
		}

#pragma warning disable CS8602

		// The 8602 warning is disabled because the members do mostly return nullable values,
		// but this ancient library was written before nullable reference types were introduced.
		// If some members are accesed before the Parse method called then they might crash,
		// which is the traditional result.

		/// <summary>
		/// Gets a flag indicating if the only argument is the single switch <c>/?</c>.
		/// </summary>
		public bool IsHelp => Positionals.Length == 0 && Switches.Length == 1 && Switches[0].Name == "?" && Switches[0].Values.Length == 0;

		/// <summary>
		/// Gets a flag indicating if no arguments of any type are specifeid.
		/// </summary>
		public bool IsEmpty => Positionals.Length == 0 && Switches.Length == 0;

		/// <summary>
		/// Gets a count of positional arguments.
		/// </summary>
		public int PositionalCount => Positionals.Length;

		/// <summary>
		/// Gets a positional argument at a specified index. Null is returned if there is no positional
		/// argument at the index.
		/// </summary>
		public string GetPositional(int index) => Positionals.ElementAtOrDefault(index);

		/// <summary>
		/// Gets a positional argument at a specified index converted to an Int32. Null is returned if there is
		/// no positional argument at the index or the value cannot be converted to an Int32.
		/// </summary>
		public int? GetPositionalInt(int index) => int.TryParse(GetPositional(index), out int n) ? n : (int?)null;

		/// <summary>
		/// Gets a count of distinct switch arguments.
		/// </summary>
		public int SwitchCount => Switches.Length;

		/// <summary>
		/// Gets a flag indicating if a simple switch argument in the format <c>/name</c> is specified or not.
		/// </summary>
		public bool HasSwitch(string name) => Switches.Any(s => s.Name == name);

		/// <summary>
		/// Gets a flag indicating if a switch argument in the format <c>/+name</c> is specified.
		/// </summary>
		public bool HasSwitchOn(string name) => Switches.FirstOrDefault(s => s.Name == name)?.Parity == true;

		/// <summary>
		/// Gets a flag indicating if a switch argument in the format <c>/-name</c> is specified.
		/// </summary>
		public bool HasSwitchOff(string name) => Switches.FirstOrDefault(s => s.Name == name)?.Parity == false;

		/// <summary>
		/// Gets the first value of a switch argument in the format <c>/name value</c>. Null is returned if the
		/// switch is not specified or it has no values.
		/// </summary>
		public string GetSwitch(string name) => Switches.FirstOrDefault(s => s.Name == name)?.Values.FirstOrDefault();

		/// <summary>
		/// Gets a reference to a <see cref="Switch"/> class instance containing full information about a switch.
		/// Null is returned if the switch is not found. This is the only way to get the <see cref="Switch.Parity"/>
		/// of a switch.
		/// </summary>
		public Switch GetSwitchData(string name) => Switches.FirstOrDefault(s => s.Name == name);

		/// <summary>
		/// Gets the first value of a switch argument in the format <c>/name value</c> converted to an Int32. Null is returned if the
		/// switch is not specified or it has no values or the first value cannot be converted to an Int32.
		/// </summary>
		public int? GetSwitchInt(string name) => int.TryParse(GetSwitch(name), out int n) ? n : (int?)null;

		/// <summary>
		/// Gets the first value of a switch argument in the format <c>/name value</c> converted to a Double. Null is returned if the
		/// switch is not specified or it has no values or the first value cannot be converted to a Double.
		/// </summary>
		public double? GetSwitchDouble(string name) => double.TryParse(GetSwitch(name), out double d) ? d : (double?)null;

		/// <summary>
		/// Gets a switch argument value in the format <c>/name value1 value2</c> at a specified index. Null is returned if the
		/// switch is not specified or there is no value at the specified index.
		/// </summary>
		public string GetSwitchValue(string name, int index) => Switches.FirstOrDefault(s => s.Name == name)?.Values.ElementAtOrDefault(index);

		/// <summary>
		/// Gets a switch argument value in the format <c>/name value1 value2</c> at a specified index converted to an Int32.
		/// Null is returned if the switch is not specified or there is no value at the specified index or it cannot be converted to an Int32.
		/// </summary>
		public int? GetSwitchValueInt(string name, int index) => int.TryParse(GetSwitchValue(name, index), out int n) ? n : (int?)null;

		/// <summary>
		/// Gets all switch argument values as a string array. The return value will be null if the switch is not specified.
		/// The returned array may be zero-length if there are no values.
		/// </summary>
		public string[] GetSwitchValues(string name) => Switches.FirstOrDefault(s => s.Name == name)?.Values;
	}

	/// <summary>
	/// Encapsulates information parsed by a command line <i>switch</i> by the <see cref="SimpleParse"/> class.
	/// </summary>
	public sealed class Switch
	{
		/// <summary>
		/// Constructs a class representing switch values.
		/// </summary>
		/// <param name="parity">True (+) False (-) or null (not specified)</param>
		/// <param name="name">Switch name</param>
		/// <param name="values">Switch values</param>
		public Switch(bool? parity, string name, string[] values)
		{
			Parity = parity;
			Name = name;
			Values = values;
		}
		/// <summary>
		/// The name of the switch (always treated as case sensitive).
		/// </summary>
		public string Name { get; }
		/// <summary>
		/// True if the switch was in the format <c>/+name</c>, false for the format <c>/-name</c>, null if neither
		/// the <c>+</c> or <c>-</c> name prefix was specified.
		/// </summary>
		public bool? Parity { get; }
		/// <summary>
		/// Zero or more values that follow the switch argument.
		/// </summary>
		public string[] Values { get; }
	}
}
