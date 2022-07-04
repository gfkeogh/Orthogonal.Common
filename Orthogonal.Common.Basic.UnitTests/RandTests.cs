using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class RandTests : FixtureBase
	{
		const int NextMin = 0;
		const int NextMax = int.MaxValue - 1;

		const long LimitsCountBulk = 200_000_000L;
		const long LimitsCountSingle = 500_000_000L;

		[TestMethod]
		public void T100_Next_Limits_Synch()
		{
			Trace($"Limit count = {LimitsCountBulk}");
			foreach (var rand in RandAll)
			{
				NextLimits(rand);
			}
		}

		[TestMethod]
		public void T102_Next_Limits_History_Synch()
		{
			foreach (var rand in RandAll)
			{
				RunLimitHistory(rand, LimitsCountSingle);
			}
		}

		[TestMethod]
		public void T110_Next_Limits_Parallel()
		{
			Trace($"Limit count = {LimitsCountBulk}");
			Parallel.ForEach(RandAll, (r) => NextLimits(r));
		}

		[TestMethod]
		public void T112_Next_Limits_History_Parallel()
		{
			Parallel.ForEach(RandAll, (r) => RunLimitHistory(r, LimitsCountSingle));
		}

		[TestMethod]
		public void T200_Ecuyer_88_Limits()
		{
			NextShowLimits(new RandEcuyer88());
		}

		[TestMethod]
		public void T210_Ecuyer_88S_Limits()
		{
			NextShowLimits(new RandEcuyer88S());
		}

		[TestMethod]
		public void T220_Ecuyer_LFSR113_Limits()
		{
			NextShowLimits(new RandEcuyerLFSR113());
		}

		[TestMethod]
		public void T230_Ecuyer_LFSR258_Limits()
		{
			NextShowLimits(new RandEcuyerLFSR258());
		}

		[TestMethod]
		public void T240_Ecuyer_MRG63k3a_Limits()
		{
			NextShowLimits(new RandEcuyerMRG63k3a());
		}

		[TestMethod]
		public void T300_ISAAC_Limits()
		{
			NextShowLimits(new RandIsaac());
		}

		[TestMethod]
		public void T700_History_Ecuyer_88()
		{
			RunLimitHistory(new RandEcuyer88(), 200_000_000);
		}

		void NextLimits(IRandom rand)
		{
			DateTime start = DateTime.Now;
			int min = int.MaxValue;
			int max = int.MinValue;
			for (long i = 0; i < LimitsCountBulk; i++)
			{
				int r = rand.Next();
				if (r < min) min = r;
				if (r > max) max = r;
				if (r == NextMin && r == NextMax) break;
			}
			double secs = DateTime.Now.Subtract(start).TotalSeconds;
			double speed = LimitsCountBulk / secs;
			double mspeed = speed / (1000000.0 * secs);
			Trace($"{rand.GetType().Name,-20} | {min,6} {min:x8} | {max,10} {max:x8} | {secs,8:f1} {mspeed,7:f2} M/sec");
		}

		void RunLimitHistory(IRandom rand, long count)
		{
			var jser = new JsonSerializerOptions() { WriteIndented = true };
			string name = rand.GetType().Name;
				var histdir = new DirectoryInfo(Path.Combine(Path.GetTempPath(), "RandHistory"));
			if (!histdir.Exists)
			{
				histdir.Create();
			}
			var file = new FileInfo(Path.Combine(histdir.FullName, name + ".json"));
			RandLimitHistory hist;
			if (file.Exists)
			{
				hist = JsonSerializer.Deserialize<RandLimitHistory>(File.ReadAllText(file.FullName));
				hist.CurrentLimits.Clear();
			}
			else
			{
				hist = new RandLimitHistory();
				hist.Init(name);
			}
			hist.Active = true;
			void Save() => File.WriteAllText(file.FullName, JsonSerializer.Serialize(hist, jser));
			Save();
			int min = int.MaxValue;
			int max = int.MinValue;
			for (long i = 0; i < count; i++)
			{
				bool changed = false;
				int r = rand.Next();
				if (r < min)
				{
					min = r;
					changed = true;
				}
				if (r > max)
				{
					max = r;
					changed = true;
				}
				if (changed)
				{
					var curr = new RandLimit() { Time = DateTime.UtcNow, Count = i, Min = min, Max = max };
					hist.CurrentLimits.Add(curr);
					Save();
				}
				if (r == NextMin && r == NextMax) break;
			}
			var limit = new RandLimit() { Time = DateTime.UtcNow, Count = count, Min = min, Max = max };
			hist.LimitHistory.Add(limit);
			hist.Active = false;
			Save();
		}

		void NextShowLimits(IRandom rand)
		{
			int min = int.MaxValue;
			int max = int.MinValue;
			for (long i = 0; i < LimitsCountSingle; i++)
			{
				bool changed = false;
				int r = rand.Next();
				if (r < min)
				{
					min = r;
					changed = true;
				}
				if (r > max)
				{
					max = r;
					changed = true;
				}
				if (changed)
				{
					System.Diagnostics.Trace.WriteLine($"{i,12} {min,6} {min:x8} {max,10} {max:x8}");
				}
				if (r == NextMin && r == NextMax) break;
			}
		}

		IRandom[] RandAll => new IRandom[]
		{
			new RandEcuyer88(),
			new RandEcuyer88S(),
			new RandEcuyerLFSR113(),
			new RandEcuyerLFSR258(),
			//new RandEcuyerMRG63k3a(),
			new RandIsaac(),
			new RandMT()
		};
	}
}
