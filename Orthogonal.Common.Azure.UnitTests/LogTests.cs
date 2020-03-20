using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using log4net;

namespace Orthogonal.Common.Azure.UnitTests
{
	[TestClass]
    public class LogTests
    {
		Random rand;
		ILog log;

		[TestMethod]
		public void Log_000_Random()
		{
			rand = new Random();
			log4net.Config.XmlConfigurator.Configure();
			log = LogManager.GetLogger("Logger-1");
			var tasks = Enumerable.Range(0, 3).Select(n => Task.Factory.StartNew(() => LogRunner())).ToArray();
			Console.WriteLine("Waiting for all tasks to finish...");
			Task.WaitAll(tasks);
			Thread.Sleep(1000);
			Console.WriteLine("Logger shutdown");
			LogManager.Shutdown();
			Thread.Sleep(2000);
			Console.WriteLine("Exit");
		}

		void LogRunner()
		{
			log4net.ThreadContext.Properties["SessionId"] = rand.Next(10000, 100000);
			int total = rand.Next(10, 100);
			for (int i = 0; i < total; i++)
			{
				int n = rand.Next() % 10;
				if (n == 0)
				{
					log.Warn($"Warn message {i}/{total}");
				}
				else if (n == 1)
				{
					log.Fatal($"Fatal message {i}/{total}");
				}
				else
				{
					log.Info($"Info message {i}/{total}");
				}
				try
				{
					Subroutine1(rand.Next());
				}
				catch (Exception ex)
				{
					log.Error($"Something went wrong at {i}", ex);
                }
				if (rand.NextDouble() > 0.9)
				{
					int ms = rand.Next(500, 2000);
					log.Debug($"Sleeping for {ms}");
					Thread.Sleep(ms);
				}
			}
		}

		void Subroutine1(int arg1)
		{
			Subroutine2(arg1 + 1);
		}

		void Subroutine2(int arg2)
		{
			if (rand.NextDouble() > 0.95)
			{
				int i = rand.Next() % 10;
				if (i > 6)
				{
					throw new InvalidOperationException("This is a fake error");
				}
				else if (i > 3)
				{
					throw new InvalidOperationException("This is a different kind of fake error");
				}
				else
				{
					throw new ArgumentException("This is a fake argument exception");
				}
			}
		}
	}
}
