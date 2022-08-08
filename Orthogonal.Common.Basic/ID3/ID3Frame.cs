using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Orthogonal.Common.Basic.ID3
{
	/// <summary>
	/// A lightweight class that encapsulates the data in an ID3 v2.3 frame.
	/// This class is used by the <see cref="ID3File"/> class.
	/// </summary>
	public partial class ID3Frame
	{
		readonly byte majorVersion;

		/// <summary>
		/// Constructs an ID3 frame associated with a specific ID3 version number.
		/// </summary>
		/// <param name="majorVersion">Version number of the source frame.</param>
		public ID3Frame(byte majorVersion)
		{
			this.majorVersion = majorVersion;
			Header = new byte[ID3Metrics.V2FrameHeaderLength];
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
		/// Gets a reference to the raw frame data that follows the header. An ID3 frame can contain dozens of different types of
		/// information in different binary formats. This library provides methods to parse the text contents of frames that are
		/// defined as frames that contain text or urls, which can internally contain confusing mixtures of ASCII or Unicode strings.
		/// All other more exotic frame types are not parsed and are processed as binary blobs.
		/// For more information see: <a href="https://dev.azure.com/orthogonal/Orthogonal.NTagLite" target="_blank">NTagLite Library</a>.
		/// </summary>
		public byte[] Data { get; set; }

		/// <summary>
		/// Gets or sets the ASCII string ID of the frame (see ID3 documentation).
		/// </summary>
		public string Id
		{
			get { return Encoding.ASCII.GetString(Header, 0, 4); }
			set
			{
				if (!Regex.IsMatch(value ?? "", "^[A-Z][A-Z0-9]{3}$")) throw new ArgumentException($"Set ID '{value}' expects four uppsercase alphanumeric characters");
				byte[] idbuff = Encoding.ASCII.GetBytes(value);
				Buffer.BlockCopy(idbuff, 0, Header, 0, idbuff.Length);
			}
		}

		/// <summary>
		/// Gets or sets the first frame flag byte.
		/// </summary>
		public byte? Flag1
		{
			get => Header[8];
			set => Header[8] = value ?? (byte)0;
		}

		/// <summary>
		/// Gets or sets the second frame flag byte.
		/// </summary>
		public byte? Flag2
		{
			get => Header[9];
			set => Header[9] = value ?? (byte)0;
		}

		/// <summary>
		/// Gets or sets the frame header's size bytes converted to an Int32. This value should
		/// be the same size as the <see cref="Data"/> buffer length.
		/// </summary>
		public int DataLength
		{
			get
			{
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
			set
			{
				byte[] lenbuff = BitConverter.GetBytes(value).Reverse().ToArray();
				Buffer.BlockCopy(lenbuff, 0, Header, 4, lenbuff.Length);
			}
		}

		/// <summary>
		/// Gets the parsed information from a picture frame (ID = 'APIC').
		/// Null is returned if the APIC frame contains unrecognisable data or the frame is not an APIC frame.
		/// </summary>
		/// <remarks>
		/// The APIC frame is one of the more popular frames, so this property was added to conveniently
		/// parse the contents out of the frame. The frame's image is returned as a raw byte buffer for the caller
		/// to process in whatever way is suitable on their platform. This library connot guess how the caller
		/// might want to process the image.
		/// </remarks>
		public ID3Picture Picture
		{
			get
			{
				if (Id != "APIC" || DataLength < 5) return null;
				var pic = new ID3Picture();
				int ix = Array.IndexOf(Data, (byte)0, 1);
				if (ix < 1) return null;
				pic.MimeType = Encoding.ASCII.GetString(Data, 1, ix - 1);
				++ix;
				int remain = DataLength - ix;
				if (remain < 1) return null;
				pic.Type = (ID3PictureType)Data[ix];
				++ix;
				--remain;
				if (Data[0] == ID3Metrics.Encoded_ISO_8859_1)
				{
					if (remain < 2) return null;
					int nulix = Array.IndexOf(Data, (byte)0, ix);
					if (nulix < ix) return null;
					pic.Description = ID3Metrics.GetAscii(Data, ix, nulix - ix);
					ix = nulix + 1;
				}
				else if (Data[0] == ID3Metrics.Encoded_Unicode)
				{
					if (remain < 3) return null;
					int? nulix = null;
					for (int i = ix; i < DataLength - 1; i += 2)
					{
						if (Data[i] == 0 && Data[i + 1] == 0)
						{
							nulix = i;
							break;
						}
					}
					if (nulix == null) return null;
					pic.Description = ID3Metrics.GetUnicode(Data, ix, nulix.Value - ix);
					ix = nulix.Value + 2;
				}
				else
				{
					return null;
				}
				remain = DataLength - ix;
				if (remain < 1) return null;
				pic.PictureData = new byte[remain];
				Buffer.BlockCopy(Data, ix, pic.PictureData, 0, remain);
				return pic;
			}
		}

		#endregion

		/// <summary>
		/// Dumps the frame as a string with fixed field widths for nice vertical alignment.
		/// </summary>
		/// <returns>A single line string dump of the frame.</returns>
		public string Dump()
		{
			return string.Format($"{Offset:x8} {Id,4} {Flag1,2:x2} {Flag2,2:x2} {Data.Length:x6} {Data.Length,5}");
		}
	}
}
