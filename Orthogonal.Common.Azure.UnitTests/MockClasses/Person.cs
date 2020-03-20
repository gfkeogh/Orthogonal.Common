using System;
using System.ComponentModel;

namespace Orthogonal.Common.Azure.UnitTests.MockClasses
{
	sealed class Person
	{
		[DataObjectField(true)]
		public string Role { get; set; }
		[DataObjectField(true)]
		public int Id { get; set; }
		public string Name { get; set; }
		public string Country { get; set; }
		public string Email { get; set; }
		public decimal? Salary { get; set; }
		public DateTime? Birthdate { get; set; }
		public Guid? Uid { get; set; }
		public string Note { get; set; }
		public override string ToString()
		{
			return $"({Id},{Role},{Name},{Uid})";
		}
	}
}
