using System;

namespace Orthogonal.Common.Azure.UnitTests.MockClasses
{
	sealed class BadParent
	{
		public int Id { get; set; }
		public BadConvertClass Baddie { get; set; }
	}

	sealed class BadConvertClass
    {
        public Guid Uid { get; set; }
        public string Name { get; set; }
        public double Measurement { get; set; }
    }
}
