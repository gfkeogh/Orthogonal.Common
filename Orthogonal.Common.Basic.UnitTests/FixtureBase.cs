using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests;

public class FixtureBase
{
	readonly static JsonSerializerOptions JOpts = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	protected void Trace(string message) => TestContext.WriteLine(message);

	protected void Trace(string format, params object[] args) => TestContext.WriteLine(string.Format(format, args));

	protected void TraceObj(object value)
	{
		string json = JsonSerializer.Serialize(value, JOpts);
		Trace(json);
	}

	protected string Resolve(string name)
	{
		string loc = GetType().Assembly.Location;
		return Path.Combine(Path.GetDirectoryName(loc)!, name);
	}

	protected static byte[] FromHex(string s) => Convert.FromHexString(s);

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor.
	public TestContext TestContext { get; set; }
}
