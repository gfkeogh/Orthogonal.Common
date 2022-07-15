using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Orthogonal.Common.Basic.UnitTests48
{
	public class FixtureBase
	{
		protected void Trace(string message) => TestContext.WriteLine(message);

		protected void Trace(string format, params object[] args) => TestContext.WriteLine(string.Format(format, args));

		protected string Resolve(string name)
		{
			string loc = GetType().Assembly.Location;
			return Path.Combine(Path.GetDirectoryName(loc), name);
		}

		public TestContext TestContext { get; set; }
	}
}
