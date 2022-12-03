using System;
using System.Collections.Generic;

namespace Orthogonal.Common.Basic.UnitTests48
{
	// This class is only used within Nancy Street for testing the limits of PRNG output in long-running tests.

	/// <ignore/>
	public sealed class RandLimitHistory
	{
		public void Init(string name)
		{
			Name = name;
			CurrentLimits = new List<RandLimit>();
			LimitHistory = new List<RandLimit>();
		}
		public bool Active { get; set; }
		public string Name { get; set; }
		public List<RandLimit> CurrentLimits { get; set; }
		public List<RandLimit> LimitHistory { get; set; }
	}

	public sealed class RandLimit
	{
		public DateTime Time { get; set; }
		public long Count { get; set; }
		public int Min { get; set; }
		public int Max { get; set; }
	}
}
