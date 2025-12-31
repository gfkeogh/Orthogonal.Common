using System;

namespace Orthogonal.Common.Basic.PRNG
{
	/// <summary>
	/// An interface that defines the minimum functionality implemented by all library classes
	/// that are derived from the standard <see cref="Random"/> class. The .NET class does
	/// not implement an interface, but one was added for all derived classes in this library
	/// so they can be used interchangably and to simplify testing code.
	/// </summary>
	public interface IRandom
	{
		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next"]/*'/>
		int Next();
		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next1"]/*'/>
		int Next(int maxValue);
		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next2"]/*'/>
		int Next(int minValue, int maxValue);
		/// <include file='RandDocs.xml' path='Docs/Member[@name="Next64"]/*'/>
		long NextInt64();
		/// <include file='RandDocs.xml' path='Docs/Member[@name="NextDouble"]/*'/>
		double NextDouble();
		/// <include file='RandDocs.xml' path='Docs/Member[@name="NextBytes"]/*'/>
		void NextBytes(byte[] bytes);
	}
}
