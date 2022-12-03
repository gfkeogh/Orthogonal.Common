using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.PRNG;

namespace Orthogonal.Common.Basic.UnitTests48
{
	[TestClass]
	public class RandLimitHistoryTests : FixtureBase
	{
		const int NextMin = 0;
		const int NextMax = int.MaxValue - 1;

		const long LimitsCountSingle = 500_000_000L;

		/// <summary>
		/// This test was created for specific test at Nancy Street. Multiple PRNGs are run in parallel and the history
		/// and limits of their output ranges are written to some JSON files. This accumulates the history of the limits
		/// of the ranges of each algorithm. A separate WPF application exists to read the JSON files and display the
		/// evolving limits in columns.
		/// </summary>
		[TestMethod]
		[TestCategory("Slow")]
		[Ignore("Nancy Street specific test")]
		public void T010_Limits_History_Parallel()
		{
			Parallel.ForEach(RandAll, (r) => RunLimitHistory(r, LimitsCountSingle));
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

		IRandom[] RandAll => new IRandom[]
		{
			new RandEcuyer88(),
			new RandEcuyer88S(),
			new RandEcuyerLFSR113(),
			new RandEcuyerLFSR258(),
			new RandEcuyerMRG63k3a(),
			new RandIsaac(),
			new RandMT()
		};
	}
}
