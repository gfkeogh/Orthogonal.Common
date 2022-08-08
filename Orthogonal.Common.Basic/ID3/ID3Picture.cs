namespace Orthogonal.Common.Basic.ID3
{
	/// <summary>
	/// Enumeration of picture type (see ID3 v2.3 section 4.15).
	/// </summary>
	public enum ID3PictureType : byte
	{
		Other = 0x00,
		Icon_PNG_32x32 = 0x01,
		Other_File_Icon = 0x02,
		Cover_Front = 0x03,
		Cover_Back = 0x04,
		Leaflet_Page = 0x05,
		Media = 0x06,
		Lead_Artist = 0x07,
		Artist = 0x08,
		Conductor = 0x09,
		Band_Orchestra = 0x0A,
		Composer = 0x0B,
		Lyricist = 0x0C,
		Recording_Location = 0x0D,
		During_Recording = 0x0E,
		During_Performance = 0x0F,
		Movie_Capture = 0x10,
		Fish = 0x11,
		Illustration = 0x12,
		Band_Logotype = 0x13,
		Publisher_Logotype = 0x14
	}

	/// <summary>
	/// Encapsulates information in an ID3 v2.3 picture frame.
	/// </summary>
	public sealed class ID3Picture
	{
		/// <summary>
		/// ASCII Mime Type.
		/// </summary>
		public string MimeType { get; set; }
		/// <summary>
		/// Picture type.
		/// </summary>
		public ID3PictureType Type { get; set; }
		/// <summary>
		/// Picture description.
		/// </summary>
		public string Description { get; set; }
		/// <summary>
		/// Picture data buffer.
		/// </summary>
		public byte[] PictureData { get; set; }
	}
}
