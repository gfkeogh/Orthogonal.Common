using System;
using System.ComponentModel;

namespace Orthogonal.Common.Azure.UnitTests.MockClasses
{
	sealed class AllData
	{
		public int Id { get; set; }
		public uint TheUInt { get; set; }
		public string TheString { get; set; }
		public string[] TheStrings { get; set; }
		public long TheLong { get; set; }
		public ulong TheULong { get; set; }
		public Guid? TheGuid { get; set; }
		public byte TheByte { get; set; }
		public sbyte TheSByte { get; set; }
		public float TheFloat { get; set; }
		public double TheDouble { get; set; }
		public short TheShort { get; set; }
		public ushort TheUShort { get; set; }
		public DateTime TheTime { get; set; }
		public DateTimeOffset TheTimeOffset { get; set; }
		public GoodConvertClass Goody { get; set; }
		public override string ToString()
		{
			return $"({Id},{TheString},{TheLong},{TheGuid})";
		}
	}
}
