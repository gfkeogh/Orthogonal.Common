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

#if NETFRAMEWORK
	public static byte[] FromHex(string hex)
	{
		if (hex == null) throw new ArgumentNullException(nameof(hex));
		if (hex.Length % 2 != 0) throw new FormatException("Hex string must have an even length.");

		byte[] bytes = new byte[hex.Length / 2];
		for (int i = 0; i < hex.Length; i += 2)
		{
			bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
		}
		return bytes;
	}
#else
	public static byte[] FromHex(string hex) => Convert.FromHexString(hex);
#endif

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor.
	public TestContext TestContext { get; set; }
}
