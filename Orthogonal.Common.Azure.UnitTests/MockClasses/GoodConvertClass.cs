using System;
using System.ComponentModel;
using System.Globalization;

namespace Orthogonal.Common.Azure.UnitTests.MockClasses
{
	[TypeConverter(typeof(GoodConvertClassConverter))]
    sealed class GoodConvertClass
    {
        public int Id { get; set; }
        public string Name { get; set; }
		public override string ToString()
		{
			return $"({Id},{Name})";
		}
	}

    sealed class GoodConvertClassConverter : TypeConverter
    {
        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            return destinationType == typeof(string);
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            return sourceType == typeof(string);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            var cls = (GoodConvertClass)value;
            return $"{cls.Id}•{cls.Name}";
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string[] parts = ((string)value).Split("•".ToCharArray());
            return new GoodConvertClass()
            {
                Id = int.Parse(parts[0]),
                Name = parts[1]
            };
        }
    }
}
