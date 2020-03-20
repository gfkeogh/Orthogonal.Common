using System;

namespace Orthogonal.Common.Azure.UnitTests.MockClasses
{
	sealed class StandardData
    {
        public int Id { get; set; }
        public Guid Uid { get; set; }
        public string Name { get; set; }
        public int Num { get; set; }
        public long Bignum { get; set; }
        public bool Flag { get; set; }
        public double Doubler { get; set; }
        public byte[] Buffer { get; set; }
        public DateTime TimeNow { get; set; }
        public DateTime TimeUtc { get; set; }
		public DateTime TimeMade { get; set; }
		public DateTimeOffset TimeoffNow { get; set; }
        public DateTimeOffset TimeoffUtc { get; set; }
        public GoodConvertClass Goodie { get; set; }
    }
}
