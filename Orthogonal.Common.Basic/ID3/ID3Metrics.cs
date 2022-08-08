using System;
using System.Linq;
using System.Text;

namespace Orthogonal.Common.Basic.ID3
{
	/// <summary>
	/// An enumeration describing which tags will be written by the <see cref="ID3File.UpdateNormalized(int,ID3UpdateTags)"/> method.
	/// </summary>
	public enum ID3UpdateTags
	{
		/// <summary>
		/// No tags will be written.
		/// </summary>
		None,
		/// <summary>
		/// Only a V1 tag will be written.
		/// </summary>
		V1Only,
		/// <summary>
		/// Only a V2 tag will be written.
		/// </summary>
		V2Only,
		/// <summary>
		/// Both V2 and V1 tags will be written.
		/// </summary>
		V2andV1,
		/// <summary>
		/// Write whichever tags were present in the original parsed file.
		/// </summary>
		Preserve
	}

	/// <summary>
	/// Defines a set of frame types that have similar data structure.
	/// </summary>
	public enum FrameType
	{
		Undefined,
		EncText,
		EncLangText,
		EncDescText,
		EncLangDescText,
		Url,
		EncDescUrl
	}

	/// <summary>
	/// Internally used to define a frame type and the frame IDs that are of that type.
	/// </summary>
	struct TypeLookup
	{
		public FrameType Type;
		public string[] Ids;
	}

	/// <summary>
	/// A static ID3 processing utility class to hold constants and simple helper methods.
	/// </summary>
	public static class ID3Metrics
	{
		/// <summary>
		/// The length of a V2.3+ tag header.
		/// </summary>
		public const int V2HeaderLength = 10;
		/// <summary>
		/// The length of a V2.3+ frame header.
		/// </summary>
		public const int V2FrameHeaderLength = 10;
		/// <summary>
		/// The length of the V1 tag.
		/// </summary>
		public const int V1TagLength = 128;
		/// <summary>
		/// Encoding byte indicating an ASCII (ISO-8859-1) encoded frame.
		/// </summary>
		public const byte Encoded_ISO_8859_1 = 0;
		/// <summary>
		/// Encoding byte indicating a Unicode encoded frame, either LE or BE.
		/// </summary>
		public const byte Encoded_Unicode = 1;
		/// <summary>
		/// The byte-order-marker bytes for Unicode little endian.
		/// </summary>
		public static readonly byte[] BomLE;
		/// <summary>
		/// The byte-order-marker bytes for Unicode big endian.
		/// </summary>
		public static readonly byte[] BomBE;

		/// <summary>
		/// The following representation of how a frame type is associated with a set
		/// of frame IDs is partly stolen from the Orthogonal.NTagLite library. These
		/// text and url frames are the only ones supported by this library, all others
		/// are treated as typeless blobs.
		/// </summary>
		static public readonly string[] Typelines = new string[]
		{
			"EncText,TIT1,TIT2,TIT3,TPE1,TPE2,TPE3,TPE4,TALB,TOAL,TOFN,TOLY,TOPE,TORY,TBPM,TCOM,TCON,TCOP,TENC,TEXT,TRCK,TOWN,TMED,TPUB,TKEY,TPOS,TRDA,TRSN,TRSO,TFLT,TIME,TLAN,TLEN,TSIZ,TSRC,TSSE,TYER,IPLS,TDAT,TDLY",
			"EncLangText,USER",
			"EncDescText,TXXX",
			"EncLangDescText,USLT,COMM",
			"Url,WOAR,WPUB,WCOP,WOAF,WOAS,WORS,WPAY,WCOM",
			"EncDescUrl,WXXX"
		};

		internal static readonly string[] IdMulti = new string[] { "TXXX", "USLT", "COMM", "WOAR", "WCOM", "WXXX" };
		internal static readonly TypeLookup[] Lookups;
		internal static readonly Encoding EncIso;
		internal static readonly Encoding EncLE;
		internal static readonly Encoding EncBE;

		static ID3Metrics()
		{
			EncIso = Encoding.GetEncoding("iso-8859-1");
			EncLE = new UnicodeEncoding(false, true, true);
			EncBE = new UnicodeEncoding(true, true, true);
			BomLE = EncLE.GetPreamble();
			BomBE = EncBE.GetPreamble();
			var query = from t in Typelines
						let tokens = t.Split(',')
						select new TypeLookup()
						{
							Type = (FrameType)Enum.Parse(typeof(FrameType), tokens[0]),
							Ids = tokens.Skip(1).ToArray()
						};
			Lookups = query.ToArray();
		}

		/// <summary>
		/// Converts a frame ID to its format type enum.
		/// </summary>
		/// <param name="id">Frame ID to lookup and convert.</param>
		/// <returns>A <c>FrameType</c> enumeration, which is <c>Unknown</c> if the <paramref name="id"/> is not recognised.</returns>
		public static FrameType IdToType(string id) => Lookups.FirstOrDefault(x => x.Ids.Contains(id)).Type;

		/// <summary>
		/// Determines if text must be encoded in a frame as unicode.
		/// </summary>
		/// <param name="text">Text to test.</param>
		/// <returns>True or False, or null indicating unknown due to lack of characters.</returns>
		public static bool? IsTextUnicode(string text)
		{
			if (string.IsNullOrEmpty(text)) return null;
			return text.Any(c => c > 0x7f);
		}

		/// <summary>
		/// Determiknes if text contains bad control characters.
		/// </summary>
		/// <param name="text">Text to test.</param>
		/// <returns>True or False, or null indicating unknown due to lack of characters.</returns>
		public static bool? IsTextBadChars(string text)
		{
			if (string.IsNullOrEmpty(text)) return null;
			return text.Any(c => c < 9 || (c > 10 && c < 32));
		}

		/// <summary>
		/// Determines if a frame ID can have multiple entries in a tag.
		/// </summary>
		/// <param name="id">The frame ID to check.</param>
		/// <returns>True or False.</returns>
		public static bool AllowMulti(string id) => IdMulti.Contains(id);

		public static string GetAscii(byte[] data, int off, int count)
		{
			return EncIso.GetString(data, off, count);
		}

		public static string GetUnicode(byte[] data, int off, int count)
		{
			if ((count % 2) != 0) return null;
			Encoding uenc = EncLE;
			if (count >= 3)
			{
				if (data[off] == BomLE[0] && data[off + 1] == BomLE[1])
				{
					off += 2;
					count -= 2;
				}
				else if (data[off + 1] == BomBE[0] && data[off + 1] == BomBE[1])
				{
					uenc = EncBE;
					off += 2;
					count -= 2;
				}
			}
			return uenc.GetString(data, off, count);
		}
	}
}
