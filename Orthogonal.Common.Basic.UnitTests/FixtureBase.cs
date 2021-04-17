using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace Orthogonal.Common.Basic.UnitTests
{
	public class FixtureBase
	{
		protected void Trace(string message)
		{
			TestContext.WriteLine(message);
		}

		protected void Trace(string format, params object[] args)
		{
			TestContext.WriteLine(string.Format(format, args));
		}

		protected string Resolve(string name)
		{
			string loc = GetType().Assembly.Location;
			return Path.Combine(Path.GetDirectoryName(loc), name);
		}

		TestContext testContextInstance;
		[CLSCompliant(false)]
		public TestContext TestContext
		{
			get { return testContextInstance; }
			set { testContextInstance = value; }
		}
	}
}
