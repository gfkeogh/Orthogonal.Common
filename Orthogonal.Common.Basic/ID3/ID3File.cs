using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Orthogonal.Common.Basic.ID3
{
	/// <summary>
	/// A lightweight class that performs simple manipulation of ID3 v2.x and v1.x tagged files.
	/// The class is not designed for complex tag manipulation, it is intended for use in utilities
	/// that need to easily parse the tags in files and return summary information about the offsets,
	/// lengths and contents of all important tag and data structures in the file. A more comprehensive
	/// ID3 processing library can be found in the <a href="https://dev.azure.com/orthogonal/Orthogonal.NTagLite" target="_blank">NTagLite project</a>.
	/// </summary>
	public class ID3File
	{
		ID3File()
		{
			Frames = new List<ID3Frame>();
		}

		#region Properties

		/// <summary>
		/// Gets a reference to an enumerable collection of <see cref="ID3Frame"/> objects in the file's V2 tag.
		/// </summary>
		public List<ID3Frame> Frames { get; }

		/// <summary>
		/// Gets the full name of the file that was parsed.
		/// </summary>
		public string FullName { get; private set; }

		/// <summary>
		/// Gets the length of the file that was parsed.
		/// </summary>
		public int FileLength { get; private set; }

		/// <summary>
		/// Gets the created UTC time of the file that was parsed.
		/// </summary>
		public DateTime CreatedTime { get; private set; }

		/// <summary>
		/// Gets the last modified UTC time of the file that was parsed.
		/// </summary>
		public DateTime ModifiedTime { get; private set; }

		/// <summary>
		/// Gets a flag indicating if a V2 tag was found at the start of the file.
		/// </summary>
		public bool V2Found { get; private set; }

		/// <summary>
		/// Gets a flag indicating if a V1 tag was found at the end of the file.
		/// </summary>
		public bool V1Found { get; private set; }

		/// <summary>
		/// Gets a reference to the raw V2 header bytes.
		/// </summary>
		public byte[] Header { get; private set; }

		/// <summary>
		/// Gets the major version of the V2 tag.
		/// </summary>
		public byte? MajorVersion => Header?[3];

		/// <summary>
		/// Gets the minor version of the V2 tag.
		/// </summary>
		public byte? MinorVersion => Header?[4];

		/// <summary>
		/// Gets a flag indicating if the tag is unsynchronised.
		/// </summary>
		public bool? IsUnsynch => V2Found ? (Header[5] & 0x80) == 0x80 : (bool?)null;

		/// <summary>
		/// Gets a flag indicating if the tag is compressed (only the old v2.2 tag support compression).
		/// </summary>
		public bool? IsCompressed => null;

		/// <summary>
		/// Gets a flag indicating if the V2.3 or v2.4 tag has an extended header.
		/// </summary>
		public bool? IsExtended => V2Found ? (Header[5] & 0x40) == 0x40 : (bool?)null;

		/// <summary>
		/// Gets a flag indicating if the V2.3 or v2.4 tag is experimental.
		/// </summary>
		public bool? IsExperimental => V2Found ? (Header[5] & 0x20) == 0x20 : (bool?)null;

		/// <summary>
		/// Gets a flag indicating if a V2.4 footer is present.
		/// </summary>
		public bool? IsFooterPresent => (MajorVersion == 4) ? ((Header[5] & 0x10) == 0x10) : (bool?)null;

		/// <summary>
		/// Gets an Int32 size of the V2 tag. The size includes all frames and optional following padding.
		/// The value is calculated by taking the unsynchronised 7-bit size bytes out of the V2 header and 
		/// converting them back to an Int32.
		/// </summary>
		public int? V2Size => (V2Found) ? (Header[6] << 21) | (Header[7] << 14) | (Header[8] << 7) | Header[9] : (int?)null;

		/// <summary>
		/// Gets the offset of the optional V2 padding which is immediately after the last V2 frame.
		/// </summary>
		public int? PaddingOffset => V2Found ? Header.Length + Frames.Sum(f => f.Header.Length + f.Data.Length) : (int?)null;

		/// <summary>
		/// Gets the length of the V2 padding.
		/// </summary>
		public int? PaddingLength
		{
			get
			{
				int end = AudioOffset ?? FileLength - (V1Found ? ID3Metrics.V1TagLength : 0);
				return V2Found ? end - PaddingOffset : (int?)null;
			}
		}

		/// <summary>
		/// Gets the offset of the audio data synch bytes.
		/// </summary>
		public int? AudioOffset { get; private set; }

		/// <summary>
		/// Gets the length of the audio data.
		/// </summary>
		public int? AudioLength { get; private set; }

		/// <summary>
		/// Gets a reference to a buffer holding a maximum of 64 leading bytes of the audio data.
		/// </summary>
		public byte[] AudioBufferStart { get; private set; }

		#endregion

		#region Methods

		/// <summary>
		/// Updates or inserts a frame with raw byte array data. The method can be used to create non text or url
		/// frames that have unusual contents. The <see cref="ID3DataBuilder"/> class can be used to more easily
		/// build a buffer out of data segments.
		/// </summary>
		/// <param name="id">The ID of the frame to insert or replace.</param>
		/// <param name="flag1">Frame flag-1 byte.</param>
		/// <param name="flag2">Frame flag-2 byte</param>
		/// <param name="data">The raw data for the new frame.</param>
		/// <param name="append">True to always append the frame to the collection, False to replace any existing
		/// frame with the same ID. Note that only a small number of frame IDs allow duplicates.</param>
		/// <returns>A reference to the added or updated frame.</returns>
		public ID3Frame UpsertFrame(string id, byte flag1, byte flag2, byte[] data, bool append = false)
		{
			if (id == null) throw new ArgumentNullException(nameof(id));
			if (data == null) throw new ArgumentNullException(nameof(data));
			EnsureTag23();
			if (MajorVersion != 3) throw new NotSupportedException($"Add frame to tag version {MajorVersion}");
			var frame = new ID3Frame(MajorVersion.Value)
			{
				Id = id,
				Flag1 = flag1,
				Flag2 = flag2,
				DataLength = data.Length,
				Data = data
			};
			if (append)
			{
				Frames.Add(frame);
			}
			else
			{
				var existing = Frames.FirstOrDefault(f => f.Id == id);
				if (existing != null)
				{
					existing.Flag1 = frame.Flag1;
					existing.Flag2 = frame.Flag2;
					existing.DataLength = frame.DataLength;
					existing.Data = frame.Data;
				}
				else
				{
					Frames.Add(frame);
				}
			}
			return frame;
		}

		/// <summary>
		/// Updates or inserts a text frame. The <paramref name="id"/> of the frame dictates which format category the frame falls into and
		/// what fields it can contain (see <a href="https://id3.org/id3v2.3.0" target="_blank">id3.org</a> for details). An exception is
		/// thrown if the <paramref name="lang"/> or <paramref name="description"/> parameters are specified but the frame format for the
		/// <paramref name="id"/> does not support them.
		/// </summary>
		/// <param name="id">The frame ID to update or insert.</param>
		/// <param name="flag1">Frame flag-1 byte.</param>
		/// <param name="flag2">Frame flag-2 byte</param>
		/// <param name="lang">Optional three character ISO-639-2 language code.</param>
		/// <param name="description">Optional description.</param>
		/// <param name="text">Required text.</param>
		/// <param name="append">True to forcibly append the frame to the collection even if it creates illegal
		/// duplicate IDs. False to replace the data in the first existing frame with the <paramref name="id"/> if
		/// one exists, otherwise it will be inserted.</param>
		/// <returns></returns>
		/// <exception cref="ArgumentNullException">Thrown if the <paramref name="id"/> or <paramref name="text"/> are null.</exception>
		/// <exception cref="ArgumentException">Thrown if any of the parmeters are incorrectly formatted or not recognised.</exception>
		/// <exception cref="InvalidOperationException">Thrown if an attempt is made to create a frame that does not support all of
		/// the provided parameters. For example, creating a TXXX frame with the <paramref name="lang"/> parameter not null will
		/// throw because that frame type does not support a language field.</exception>
		public ID3Frame UpsertTextFrame(string id, byte flag1, byte flag2, string lang, string description, string text, bool append = false)
		{
			if (id == null) throw new ArgumentNullException(nameof(id));
			if (string.IsNullOrEmpty(text)) throw new ArgumentException("Value is null or empty", nameof(text));
			if (ID3Metrics.IsTextBadChars(text) == true) throw new ArgumentException("Text contains unacceptable control characters");
			if (ID3Metrics.IsTextBadChars(description) == true) throw new ArgumentException("Description contains unacceptable control characters");
			if (lang != null && !Regex.IsMatch(lang, "^[a-z]{3}$")) throw new ArgumentException("Language must be 3 lowercase characters (ISO-639-2)");
			FrameType type = ID3Metrics.IdToType(id);
			if (type == FrameType.Undefined) throw new ArgumentException($"Frame ID '{id}' is not a recognised text frame type", nameof(id));
			if (lang != null && (type != FrameType.EncLangText && type != FrameType.EncLangDescText)) throw new InvalidOperationException($"Frame ID {id} type {type} does not support language");
			if (description != null && (type != FrameType.EncDescText && type != FrameType.EncLangDescText && type != FrameType.EncDescUrl)) throw new InvalidOperationException($"Frame ID {id} type {type} does not support description");
			bool uniText = ID3Metrics.IsTextUnicode(text) == true;
			bool uniDesc = ID3Metrics.IsTextUnicode(description) == true;
			var db = new ID3DataBuilder();
			// ┌───────────────────────────────────────────────────┐
			// │  ENC + AsciiText                                  │
			// │  ENC + BOM + UnicodeText                          │
			// └───────────────────────────────────────────────────┘
			if (type == FrameType.EncText)
			{
				if (uniText)
				{
					db.AddUniEnc();
					db.AddUniText(text);
				}
				else
				{
					db.AddAscEnc();
					db.AddAscText(text);
				}
			}
			// ┌─────────────────────< USER >──────────────────────┐
			// │  ENC + Lang + AsciiText                           │
			// │  ENC + Lang + BOM + UnicodeText                   │
			// └───────────────────────────────────────────────────┘
			else if (type == FrameType.EncLangText)
			{
				if (uniText)
				{
					db.AddUniEnc();
					db.AddLang(lang);
					db.AddUniText(text);
				}
				else
				{
					db.AddAscEnc();
					db.AddLang(lang);
					db.AddAscText(text);
				}
			}
			// ┌─────────────────────< TXXX >──────────────────────┐
			// │  ENC + AsciiDesc + \0 + AsciText                  │
			// │  ENC + UnicodeDesc + \0\0 + UnicodeText           │
			// └───────────────────────────────────────────────────┘
			else if (type == FrameType.EncDescText)
			{
				if (uniDesc || uniText)
				{
					db.AddUniEnc();
					db.AddUniText(description);
					db.AddUniText("\0");
					db.AddUniText(text);
				}
				else
				{
					db.AddAscEnc();
					db.AddAscText(description);
					db.AddAscText("\0");
					db.AddAscText(text);
				}
			}
			// ┌───────────────────< USLT COMM >─────────────────────┐
			// │  ENC + Lang + AsciiDesc + \0 + AsciText             │
			// │  ENC + Lang + UnicodeDesc + \0\0 + UnicodeText      │
			// └─────────────────────────────────────────────────────┘
			else if (type == FrameType.EncLangDescText)
			{
				if (uniDesc || uniText)
				{
					db.AddUniEnc();
					db.AddLang(lang);
					db.AddUniText(description);
					db.AddUniText("\0");
					db.AddUniText(text);
				}
				else
				{
					db.AddAscEnc();
					db.AddLang(lang);
					db.AddAscText(description);
					db.AddAscText("\0");
					db.AddAscText(text);
				}
			}
			// ┌──────────────────────────────────────────────────┐
			// │  AsciiUrl                                        │
			// └──────────────────────────────────────────────────┘
			else if (type == FrameType.Url)
			{
				db.AddAscText(text);
			}
			// ┌─────────────────────< WXXX >─────────────────────┐
			// │  ENC + AsciiDesc + \0 + AsciiUrl                 │
			// │  ENC + UnicodeDesc + \0\0 + AsciiUrl             │
			// └──────────────────────────────────────────────────┘
			else if (type == FrameType.EncDescUrl)
			{
				if (uniDesc || uniText)
				{
					db.AddUniEnc();
					db.AddUniText(description);
					db.AddUniText("\0");
					db.AddAscText(text);
				}
				else
				{
					db.AddAscEnc();
					db.AddAscText(description);
					db.AddAscText("\0");
					db.AddAscText(text);
				}
			}
			return UpsertFrame(id, flag1, flag2, db.ToData(), append);
		}

		/// <summary>
		/// Parses an ID3 v2.x and V1.x tagged file and extracts important information that defines
		/// the offsets and lengths of the headers, frames and data within the file.
		/// </summary>
		/// <param name="file">The <see cref="FileInfo"/> object of the file to be parsed.</param>
		/// <returns>An ID3File object reference.</returns>
		/// <exception cref="NotSupportedException">Thrown if an ID3 tag is found with an unrecognised version or
		/// any advanced features or formatting that is too complicated for this utility class to parse.</exception>
		public static ID3File Parse(FileInfo file)
		{
			using (var fs = new FileStream(file.FullName, FileMode.Open, FileAccess.Read))
			{
				var f = new ID3File
				{
					FullName = file.FullName,
					FileLength = (int)file.Length,
					CreatedTime = file.CreationTimeUtc,
					ModifiedTime = file.LastWriteTimeUtc
				};
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				// Look for a V1 tag first as we need
				// to know this later. The contents
				// of the V1 tag are not parsed.
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				if (file.Length >= ID3Metrics.V1TagLength)
				{
					fs.Seek(-ID3Metrics.V1TagLength, SeekOrigin.End);
					var v1buff = Read(fs, ID3Metrics.V1TagLength);
					string v1id = Encoding.ASCII.GetString(v1buff, 0, 3);
					if (v1id == "TAG")
					{
						f.V1Found = true;
					}
					fs.Seek(0, SeekOrigin.Begin);
				}
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				// Look for a V2 header and frames
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				byte[] tempheader = new byte[10];
				int count = Read(fs, tempheader);
				string tempid = Encoding.ASCII.GetString(tempheader, 0, 3);
				if (count == 10 && tempid == "ID3")
				{
					f.Header = tempheader;
					f.V2Found = true;
					if (f.MajorVersion < 3 || f.MajorVersion > 4)
					{
						throw new NotSupportedException($"ID3 version 2.{f.MajorVersion}.{f.MinorVersion}");
					}
					if (f.IsUnsynch == true)
					{
						throw new NotSupportedException($"ID3 version 2.{f.MajorVersion}.{f.MinorVersion} unsynchronisation");
					}
					if (f.IsExtended == true)
					{
						// Read and ignore the extended header
						var xheadbuff = Read(fs, 4);
						int xheadsize = (xheadbuff[0] << 24) | (xheadbuff[1] << 16) | (xheadbuff[3] << 8) | xheadbuff[4];
						Read(fs, xheadsize);
					}
					//~~~~~~~~~~~~~~~~~~~~~~~~~
					// Loop thorugh the frames
					//~~~~~~~~~~~~~~~~~~~~~~~~~
					int stopOffset = f.V2Size.Value + f.Header.Length;
					while (fs.Position < stopOffset)
					{
						var frame = new ID3Frame(f.MajorVersion.Value)
						{
							Offset = (int)fs.Position
						};
						Read(fs, frame.Header);
						if (!Regex.IsMatch(frame.Id, "^[A-Z0-9]+$"))
						{
							// This early break condition to detect reading past the
							// last frame is questionable. There may be unusual conditions
							// that cause an overrun of the loop and a possible crash.
							break;
						}
						// The raw frame data (following the header) is read now.
						// The data is not interpreted, it's regarded as a blob
						// until other features try to parse it.
						frame.Data = new byte[frame.DataLength];
						Read(fs, frame.Data);
						f.Frames.Add(frame);
					}
					// The search for audio data begins after the tag
					// (after the header, frames and any padding).
					fs.Position = ID3Metrics.V2HeaderLength + f.V2Size.Value;
				}
				else
				{
					// There is no V2 tag so the search for audio data begins at the start of the file.
					fs.Seek(0, SeekOrigin.Begin);
				}
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				// Look for the first byte aligned 11 consecutive 
				// 1 bits ($FFE_) which probably indicate the
				// audio synch header has been found. It may be a
				// fake one, but a more aggressive search is not
				// of much value at the moment.
				//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
				while (fs.Position < (file.Length - 1 - (f.V1Found ? ID3Metrics.V1TagLength : 0)))
				{
					byte b1 = (byte)fs.ReadByte();
					if (b1 == 0xff)
					{
						byte b2 = (byte)fs.ReadByte();
						if ((b2 & 0xe0) == 0xe0)
						{
							f.AudioOffset = (int)(fs.Position - 2);
							f.AudioLength = (int)file.Length - f.AudioOffset.Value - (f.V1Found ? ID3Metrics.V1TagLength : 0);
							int startlen = Math.Min(64, f.AudioLength.Value);
							f.AudioBufferStart = new byte[startlen];
							fs.Seek(-2, SeekOrigin.Current);
							fs.Read(f.AudioBufferStart, 0, startlen);
							break;
						}
					}
				}
				return f;
			}
		}

		/// <summary>
		/// Updates the original file that was parsed to create this ID3File instance. The tag, frames, padding and audio
		/// data are written with all sizes and offsets guaranteed to be correct according to the ID3 standards.
		/// </summary>
		/// <param name="requestPadding">The approximate amount of padding that will be added after the frames and before
		/// the audio data. The value may be rounded so that the audio data following the padding is written at a position that
		/// is on a quad-word (a multiple of 16). The default value is 1024.
		/// </param>
		/// <param name="updateTag">A <see cref="ID3UpdateTags"/> enumeration value specifying which tags will be written to
		/// the updated file. the default value is <see cref="ID3UpdateTags.Preserve"/>.</param>
		/// <exception cref="InvalidOperationException">Thrown if the last write timestamp of the original file has been modified
		/// since it was parsed, this can be regarded as a <i>concurrency</i> failure.</exception>
		public void UpdateNormalized(int requestPadding = 1024, ID3UpdateTags updateTag = ID3UpdateTags.V2Only)
		{
			bool writeV2 = (V2Found && updateTag == ID3UpdateTags.Preserve) || updateTag == ID3UpdateTags.V2Only || updateTag == ID3UpdateTags.V2andV1;
			bool writeV1 = (V1Found && updateTag == ID3UpdateTags.Preserve) || updateTag == ID3UpdateTags.V1Only || updateTag == ID3UpdateTags.V2andV1;
			var info = new FileInfo(FullName);
			if (info.LastWriteTimeUtc != ModifiedTime)
			{
				throw new InvalidOperationException("File modified timestamp has changed");
			}
			using (var ms = new MemoryStream(FileLength))
			{
				using (var fs = new FileStream(FullName, FileMode.Open, FileAccess.Read))
				{
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					// Write the optional V2 header, frames and a
					// padding length that rounds the following data
					// up to a quad-word boundary.
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					if (writeV2)
					{
						// ┌──────────────────────────────────────────────────────────────────┐
						// │  This V2 write logic was wrong before 3.1.6 and would write a    │
						// │  corrupt tag if there was no previous V2 tag. Read the follow-   │
						// │  ing code comments carefully to be sure to write a valid tag.    │
						// └──────────────────────────────────────────────────────────────────┘
						// Calc the total size of all frames.
						int framesum = Frames.Sum(f => f.Header.Length + f.DataLength);
						// Calc the totl number bytes in the whole tag, which includes
						// padding and it's all rounded up to a 32-byte boundary.
						int tagbytes = (ID3Metrics.V2HeaderLength + framesum + requestPadding + 32) & 0x7fffffe0;
						// Write the V2 header which just contains static V2 tag data.
						ms.Write(Header, 0, 6);
						// Calc the Int32 tag header size (it excludes the tag header).
						int savesize = tagbytes - ID3Metrics.V2HeaderLength;
						// Calc syncsafe size bytes and write them.
						var sizebuff = new byte[4];
						sizebuff[3] = (byte)(savesize & 0x7f);
						sizebuff[2] = (byte)((savesize >> 7) & 0x7f);
						sizebuff[1] = (byte)((savesize >> 14) & 0x7f);
						sizebuff[0] = (byte)((savesize >> 21) & 0x7f);
						ms.Write(sizebuff, 0, 4);
						// Write all frame header + data in a loop.
						foreach (var frame in Frames)
						{
							ms.Write(frame.Header, 0, frame.Header.Length);
							ms.Write(frame.Data, 0, frame.Data.Length);
						}
						// What's left is padding bytes.
						int padlen = tagbytes - ID3Metrics.V2HeaderLength - framesum;
						ms.Write(new byte[padlen], 0, padlen);
					}
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					// Write the optional audio data
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					if (AudioOffset.HasValue)
					{
						fs.Position = AudioOffset.Value;
						const int BuffLen = 4096;
						var buff = new byte[BuffLen];
						int full = AudioLength.Value / BuffLen;
						int part = AudioLength.Value % BuffLen;
						for (int i = 0; i < full; i++)
						{
							fs.Read(buff, 0, BuffLen);
							ms.Write(buff, 0, BuffLen);
						}
						if (part > 0)
						{
							fs.Read(buff, 0, part);
							ms.Write(buff, 0, part);
						}
					}
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~
					// Write the optional V1 tag
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~
					if (writeV1)
					{
						WriteV1(ms);
					}
				}
				File.WriteAllBytes(FullName, ms.ToArray());
			}
		}

		void WriteV1(MemoryStream ms)
		{
			void WriteAsc(string s, int len)
			{
				s = (s ?? string.Empty).PadRight(len, ' ').Substring(0, len);
				byte[] buff = ID3Metrics.EncIso.GetBytes(s);
				ms.Write(buff, 0, buff.Length);
			}
			WriteAsc("TAG", 3);
			string text = Frames.FirstOrDefault(x => x.Id == "TIT2")?.Text;
			WriteAsc(text, 30);
			text = Frames.FirstOrDefault(x => x.Id == "TPE1")?.Text;
			WriteAsc(text, 30);
			text = Frames.FirstOrDefault(x => x.Id == "TALB")?.Text;
			WriteAsc(text, 30);
			var tyer = Frames.FirstOrDefault(x => x.Id == "TYER")?.Text;
			WriteAsc(tyer, 4);
			byte? trknum = null;
			var trck = Frames.FirstOrDefault(x => x.Id == "TRCK")?.Text;
			if (trck != null)
			{
				string[] parts = trck.Split('/');
				if (int.TryParse(parts[0], out int t))
				{
					trknum = (byte)t;
				}
			}
			text = Frames.FirstOrDefault(x => x.Id == "COMM")?.Text ?? Frames.FirstOrDefault(x => x.Id == "TXXX")?.Text;
			if (trck == null)
			{
				WriteAsc(text, 30);
			}
			else
			{
				WriteAsc(text, 28);
				ms.WriteByte(0);
				ms.WriteByte(trknum.Value);
			}
			ms.WriteByte(0xff);	// No genre yet
		}

		/// <summary>
		/// Dumps a summary of the parsed information as a multi-line string.
		/// </summary>
		/// <returns>A multi-line string.</returns>
		public string Dump()
		{
			const int MaxHexDump = 256;
			var lines = new List<string>
			{
				FullName,
				$"File Length {FileLength:x8} ({FileLength})",
				$"File Created  UTC {CreatedTime} ({CreatedTime.Ticks})",
				$"File Modified UTC {ModifiedTime} ({ModifiedTime.Ticks})"
			};
			if (Header != null)
			{
				int afterSize = (V2Size ?? 0) + ID3Metrics.V2HeaderLength;
				lines.Add($"ID3 2.{MajorVersion}.{MinorVersion} Size Raw {Header[6]:x2}{Header[7]:x2}{Header[8]:x2}{Header[9]:x2} Size {V2Size:x4} ({V2Size}) AfterSize {afterSize:x4} ({afterSize})");
				foreach (var frame in Frames)
				{
					string sfx1 = frame.Data.Length > MaxHexDump ? "\u2026" : "";
					lines.Add($"  {frame.Dump()} {DumpHex(frame.Data, MaxHexDump)}{sfx1}");
					lines.Add($"                                   {DumpChars(frame.Data, MaxHexDump)}");
				}
				lines.Add($"Padding Offset {PaddingOffset:x4} ({PaddingOffset}) Length {PaddingLength:x4} ({PaddingLength})");
				int gap = V2Found && AudioOffset.HasValue ? AudioOffset.Value - V2Size.Value - ID3Metrics.V2HeaderLength : 0;
				if (gap != 0)
				{
					lines.Add($"Gap {gap:x4} (between AfterSize and Audio)");
				}
			}
			if (AudioOffset.HasValue)
			{
				string sfx2 = AudioLength > MaxHexDump ? "…" : "";
				lines.Add($"Audio Offset {AudioOffset:x4} ({AudioOffset}) Length {AudioLength:x4} ({AudioLength}) {DumpHex(AudioBufferStart, MaxHexDump)}{sfx2}");
			}
			if (V1Found)
			{
				int v1off = FileLength - ID3Metrics.V1TagLength;
				lines.Add($"V1 Offset {v1off:x} ({v1off})");
			}
			return string.Join(Environment.NewLine, lines);
		}

		#endregion

		#region Private Methods

		static byte[] Read(Stream source, int length)
		{
			var buff = new byte[length];
			source.Read(buff, 0, length);
			return buff;
		}

		static int Read(Stream source, byte[] buffer)
		{
			return source.Read(buffer, 0, buffer.Length);
		}

		static string DumpHex(byte[] value, int maxlen)
		{
			return string.Join("", value.Take(maxlen).Select(b => b.ToString("x2")));
		}

		static string DumpChars(byte[] value, int maxlen)
		{
			return string.Join(" ", value.Take(maxlen).Select(b => b >= 0x20 && b < 0x80 ? (char)b : '.'));
		}

		/// <summary>
		/// If a file has been parsed with no tag information in it at all, then there will be no
		/// header buffer or information about a tag. When adding a frame in this situation it is
		/// necessary to create minimal equired information about a fake ID3 v2.3 so that processing
		/// can proceed normally as if a tag already existed.
		/// </summary>
		void EnsureTag23()
		{
			if (Header == null)
			{
				Header = new byte[ID3Metrics.V2HeaderLength];
				Header[0] = (byte)'I';
				Header[1] = (byte)'D';
				Header[2] = (byte)'3';
				Header[3] = 3;  // Version major
				Header[4] = 0;  // Version minor
				Header[5] = 0;  // No flags
								// Unsync length bytes 6-9 are not set
			}
		}

		#endregion
	}
}
