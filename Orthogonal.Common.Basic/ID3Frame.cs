using System;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A lightweight class that encapsulates the data in an ID3 v2.3 frame.
	/// This class is used by the <see cref="ID3File"/> class.
	/// </summary>
	public class ID3Frame
	{
		readonly byte majorVersion;

		public ID3Frame(byte majorVersion)
		{
			this.majorVersion = majorVersion;
			Header = new byte[majorVersion == 2 ? 6 : 10];
		}

		#region Properties

		/// <summary>
		/// The offset of the frame in the parsed file.
		/// </summary>
		public int Offset { get; set; }

		/// <summary>
		/// Gets a reference to the raw frame header bytes.
		/// </summary>
		public byte[] Header { get; private set; }

		/// <summary>
		/// Gets a reference to the raw frame data that follows the header.
		/// </summary>
		public byte[] Data { get; set; }

		/// <summary>
		/// Gets the ASCII string ID of the frame (see ID3 documentation).
		/// </summary>
		public string Id
		{
			get { return Encoding.ASCII.GetString(Header, 0, majorVersion == 2 ? 3 : 4); }
		}

		/// <summary>
		/// Gets the first frame flag byte.
		/// </summary>
		public byte? Flag1
		{
			get
			{
				if (majorVersion == 2) { return null; }
				return Header[8];
			}
		}

		/// <summary>
		/// Gets the second frame flag byte.
		/// </summary>
		public byte? Flag2
		{
			get
			{
				if (majorVersion == 2) { return null; }
				return Header[9];
			}
		}

		/// <summary>
		/// Gets the frame header's size bytes converted to an Int32. This value should
		/// be the same size as the <see cref="Data"/> buffer length.
		/// </summary>
		public int DataLength
		{
			get
			{
				if (majorVersion == 2) { return (Header[3] << 24) | (Header[4] << 8) | Header[5]; }
				if (majorVersion == 3) { return (Header[4] << 24) | (Header[5] << 16) | (Header[6] << 8) | Header[7]; }
				int safe4 = (Header[4] << 21) | (Header[5] << 14) | (Header[6] << 7) | Header[7];
				int norm4 = (Header[4] << 24) | (Header[5] << 16) | (Header[6] << 8) | Header[7];
				if (safe4 != norm4)
				{
					// The v2.4 spec says that frame lengths are synchsafe 28-bits, but
					// frames found in the wild have not been synch'd and are plain 32-bits
					// (one non-compliant app is CDex 1.70-b4-2009).
					throw new NotSupportedException($"v2.4 frame '{Id}' with ambiguous length encoding ({safe4}/{norm4})");
				}
				return norm4;
			}
		}

		#endregion

		#region Methods

		/// <summary>
		/// Dumps the frame as a string with fixed field widths for nice vertical alignment.
		/// </summary>
		/// <returns>A single line string dump of the frame.</returns>
		public string Dump()
		{
			return string.Format($"{Offset:x8} {Id,4} {Flag1,2:x2} {Flag2,2:x2} {Data.Length:x6} {Data.Length,5}");
        }

		#endregion
	}
}
