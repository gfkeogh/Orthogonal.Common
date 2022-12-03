using System.IO;
using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests48
{
	public class FixtureBase
	{
		protected void Trace(string message) => TestContext.WriteLine(message);

		protected void Trace(string format, params object[] args) => TestContext.WriteLine(string.Format(format, args));

		protected void TraceObj(object value)
		{
			string json = JsonSerializer.Serialize(value, new JsonSerializerOptions() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
			Trace(json);
		}

		protected string Resolve(string name)
		{
			string loc = GetType().Assembly.Location;
			return Path.Combine(Path.GetDirectoryName(loc), name);
		}

		public TestContext TestContext { get; set; }
	}
}
