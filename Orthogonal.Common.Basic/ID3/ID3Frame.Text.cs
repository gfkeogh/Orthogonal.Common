using System;
using System.Linq;
using System.Text;

namespace Orthogonal.Common.Basic.ID3
{
	partial class ID3Frame
	{
		/// <summary>
		/// Gets the text of a frame. If the frame type does not support text or no text is present then null is returned.
		/// </summary>
		public string Text => FD.Text;

		/// <summary>
		/// Gets the text encoding format of a frame. If the frame does not support encoding then null is returned.
		/// The ID3 V2.3 standard only recognises two encoding formats: 0x0 = ISO-8859-1; 0x1 = UNICODE LE or BE.
		/// </summary>
		public byte? TextEncoding => FD.Encoding;

		/// <summary>
		/// Gets the ISO-639-2 three character language code of a frame. If the frame does not support a language code
		/// or no language is present then null is returned.
		/// </summary>
		public string TextLanguage => FD.Lang;

		/// <summary>
		/// Gets the description text of a frame. If the frame type does not support description text or no description is present then null is returned.
		/// </summary>
		public string Description => FD.Desc;

		#region Frame Parsing

		FrameData _fd;
		FrameData FD
		{
			get
			{
				if (_fd == null)
				{
					_fd = ParseFrameData();
				}
				return _fd;
			}
		}

		FrameData ParseFrameData()
		{
			FrameData fd = new FrameData();
			FrameType type = ID3Metrics.IdToType(Id);
			int len = Math.Min(DataLength, Data.Length);
			// ┌────────────────────────────────────────────────────────────────────┐
			// │ Most common simple text frame type TITx, TPEx, etc.                │
			// │ $ENC + Ascii                                                       │
			// │ $ENC + Unicode                                                     │
			// │ $ENC + BOM + Unicode                                               │
			// └────────────────────────────────────────────────────────────────────┘
			if (type == FrameType.EncText && len >= 1)
			{
				fd.Encoding = Data[0];
				if (Data[0] == ID3Metrics.Encoded_ISO_8859_1)
				{
					fd.Text = ID3Metrics.GetAscii(Data, 1, len - 1);
				}
				else if (Data[0] == ID3Metrics.Encoded_Unicode)
				{
					fd.Text = ID3Metrics.GetUnicode(Data, 1, len - 1);
				}
			}
			// ┌────────────────────────────────────────────────────────────────────┐
			// │ Only the USER frame has this format.                               │
			// │ $ENC + LANG3 + Text                                                │
			// └────────────────────────────────────────────────────────────────────┘
			else if (type == FrameType.EncLangText && len >= 4)
			{
				fd.Encoding = Data[0];
				if (Data[1] != 0)
				{
					fd.Lang = ID3Metrics.GetAscii(Data, 1, 3);
				}
				if (Data[0] == ID3Metrics.Encoded_ISO_8859_1)
				{
					fd.Text = ID3Metrics.GetAscii(Data, 4, len - 4);
				}
				else if (Data[0] == ID3Metrics.Encoded_Unicode)
				{
					fd.Text = ID3Metrics.GetUnicode(Data, 4, len - 4);
				}
			}
			// ┌────────────────────────────────────────────────────────────────────┐
			// │ Only the TXXX frame has this format.                               │
			// │ $ENC + Desc + \0 + Text                                            │
			// └────────────────────────────────────────────────────────────────────┘
			else if (type == FrameType.EncDescText && len >= 2)
			{
				fd.Encoding = Data[0];
				var ss = Split(Data, 1, false);
				fd.Text = ss[0];
				fd.Desc = ss[1];
			}
			// ┌────────────────────────────────────────────────────────────────────┐
			// │ Only the USLT and COMM frames have this format.                    │
			// │ $ENC + LANG3 + Desc + \0 + Text                                    │
			// └────────────────────────────────────────────────────────────────────┘
			else if (type == FrameType.EncLangDescText && len >= 5)
			{
				fd.Encoding = Data[0];
				fd.Lang = Encoding.ASCII.GetString(Data, 1, 3);
				var ss = Split(Data, 4, false);
				fd.Text = ss[0];
				fd.Desc = ss[1];
			}
			// ┌────────────────────────────────────────────────────────────────────┐
			// │ Simple Url frames are in this format.                              │
			// │ AsciiUrl                                                           │
			// └────────────────────────────────────────────────────────────────────┘
			else if (type == FrameType.Url && len >= 1)
			{
				fd.Text = ID3Metrics.GetAscii(Data, 0, len);
			}
			// ┌────────────────────────────────────────────────────────────────────┐
			// │ Only the Url WXXX frame is in this format.                         │
			// │ $ENC + Desc + \0 + AsciiUrl                                        │
			// └────────────────────────────────────────────────────────────────────┘
			else if (type == FrameType.EncDescUrl && len >= 2)
			{
				fd.Encoding = Data[0];
				var ss = Split(Data, 1, true);
				fd.Text = ss[0];
				fd.Desc = ss[1];
			}
			return fd;
		}

		/// <summary>
		/// Fragile logic to split the two string parts out of a frame text. There are three combinations of description and
		/// text to deal with:
		/// 1 = (Ascii \0 Ascii) 2 = (Unicode \0\0 Unicode) 3 = (Unicode \0\0 Ascii)
		/// </summary>
		static string[] Split(byte[] data, int off, bool isUrl)
		{
			string text = null;
			string desc = null;
			if (data[0] == ID3Metrics.Encoded_ISO_8859_1)
			{
				int zix = Array.IndexOf(data, (byte)0, off);
				if (zix >= 0)
				{
					int desclen = zix - off;
					if (desclen > 0)
					{
						desc = ID3Metrics.GetAscii(data, off, desclen);
					}
					int textlen = data.Length - zix - 1;
					if (textlen > 0)
					{
						text = ID3Metrics.GetAscii(data, zix + 1, textlen);
					}
				}
			}
			else if (data[0] == ID3Metrics.Encoded_Unicode)
			{
				int? nulix = null;
				for (int i = off; i < data.Length - 1; i += 2)
				{
					if (data[i] == 0 && data[i + 1] == 0)
					{
						nulix = i;
						break;
					}
				}
				if (nulix != null)
				{
					int desclen = nulix.Value - off;
					if (desclen > 0)
					{
						desc = ID3Metrics.GetUnicode(data, off, desclen);
					}
					int textlen = data.Length - nulix.Value - 2;
					if (textlen > 0)
					{
						if (isUrl)
						{
							text = ID3Metrics.GetAscii(data, nulix.Value + 2, textlen);
						}
						else
						{
							text = ID3Metrics.GetUnicode(data, nulix.Value + 2, textlen);
						}
					}
				}
			}
			return new string[] { text, desc };
		}

		sealed class FrameData
		{
			public byte? Encoding;
			public string Lang;
			public string Desc;
			public string Text;
		}

		#endregion
	}
}
