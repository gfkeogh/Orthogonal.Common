using System;
using System.Collections.Generic;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <exclude />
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

	/// <exclude />
	public sealed class RandLimit
	{
		public DateTime Time { get; set; }
		public long Count { get; set; }
		public int Min { get; set; }
		public int Max { get; set; }
		public double MinDouble { get; set; }
		public double MaxDouble { get; set; }
	}
}
