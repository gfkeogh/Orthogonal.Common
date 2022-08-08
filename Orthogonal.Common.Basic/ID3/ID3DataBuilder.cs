using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Orthogonal.Common.Basic.ID3
{
	/// <summary>
	/// A utility class that helps build an ID3 frame's data buffer by adding different segments.
	/// </summary>
	public sealed class ID3DataBuilder
	{
		readonly List<byte[]> segments = new List<byte[]>();
		public void Clear() => segments.Clear();
		public void AddAscEnc() => segments.Add(new byte[] { ID3Metrics.Encoded_ISO_8859_1 });
		public void AddUniEnc() => segments.Add(new byte[] { ID3Metrics.Encoded_Unicode });
		public void AddByte(byte b) => segments.Add(new byte[] { b });
		public void Addbuff(byte[] buff) => segments.Add(buff);
		public void AddLang(string lang) => segments.Add(lang == null ? new byte[3] : Encoding.ASCII.GetBytes(lang));
		public void AddAscText(string text) => segments.Add(ID3Metrics.EncIso.GetBytes(text ?? string.Empty));
		public void AddUniText(string text)
		{
			if (!string.IsNullOrEmpty(text))
			{
				if (text.Length > 1 || text[0] != 0)
				{
					segments.Add(ID3Metrics.BomLE);
				}
				segments.Add(ID3Metrics.EncLE.GetBytes(text));
			}
		}
		public void AddText(string text)
		{
			if (ID3Metrics.IsTextUnicode(text) == true)
			{
				AddUniText(text);
			}
			else
			{
				AddAscText(text);
			}
		}
		public byte[] ToData()
		{
			using (var ms = new MemoryStream())
			{
				foreach (var buff in segments)
				{
					ms.Write(buff, 0, buff.Length);
				}
				return ms.ToArray();
			}
		}
	}
}
