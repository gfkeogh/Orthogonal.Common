using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Orthogonal.Common.Basic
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
	/// A lightweight class that performs simple manipulation of ID3 v2.x and v1.x tagged files.
	/// The class is not designed for complex tag manipulation, it is intended for use in utilities
	/// that need to easily parse the tags in files and return summary information about the offsets,
	/// lengths and contents of all important tag and data structures in the file. A more comprehensive
	/// ID3 processing library can be found in the <a href="https://dev.azure.com/orthogonal/Orthogonal.NTagLite" target="_blank">NTagLite project</a>.
	/// </summary>
	public class ID3File
	{
		public const int V2HeaderLength = 10;
		public const int V1TagLength = 128;

		ID3File()
		{
			_frames = new List<ID3Frame>();
		}

		#region Properties

		readonly List<ID3Frame> _frames;
		/// <summary>
		/// Gets a reference to an enumerable collection of <see cref="ID3Frame"/> objects in the file's V2 tag.
		/// </summary>
		public IEnumerable<ID3Frame> Frames
		{
			get { return _frames; }
		}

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
		public byte? MajorVersion
		{
			get { return Header?[3]; }
		}

		/// <summary>
		/// Gets the minor version of the V2 tag.
		/// </summary>
		public byte? MinorVersion
		{
			get { return Header?[4]; }
		}

		/// <summary>
		/// Gets a flag indicating if the V2.2, v2.3 or v2.4 tag is unsynchronised.
		/// </summary>
		public bool? IsUnsynch
		{
			get { return V2Found ? (Header[5] & 0x80) == 0x80 : (bool?)null; }
		}

		/// <summary>
		/// Gets a flag indicating if the v2.2 tag is compressed.
		/// </summary>
		public bool? IsCompressed
		{
			get
			{
				if (MajorVersion == 2) { return (Header[5] & 0x40) == 0x40; }
				return null;
			}
		}

		/// <summary>
		/// Gets a flag indicating if the V2.3 or v2.4 tag has an extended header.
		/// </summary>
		public bool? IsExtended
		{
			get
			{
				if (MajorVersion == 3 || MajorVersion == 4) { return (Header[5] & 0x40) == 0x40; }
				return null;
			}
		}

		/// <summary>
		/// Gets a flag indicating if the V2.3 or v2.4 tag is experimental.
		/// </summary>
		public bool? IsExperimental
		{
			get
			{
				if (MajorVersion == 3 || MajorVersion == 4) { return (Header[5] & 0x20) == 0x20; }
				return null;
			}
		}

		/// <summary>
		/// Gets a flag indicating if a V2.4 footer is present.
		/// </summary>
		public bool? IsFooterPresent
		{
			get
			{
				if (MajorVersion == 4) { return (Header[5] & 0x10) == 0x10; }
				return null;
			}
		}

		/// <summary>
		/// Gets an Int32 size of the V2 tag. The size includes all frames and optional following padding.
		/// The value is calculated by taking the unsynchronised 7-bit size bytes out of the V2 header and 
		/// converting them back to an Int32.
		/// </summary>
		public int? V2Size
		{
			get
			{
				if (V2Found) { return (Header[6] << 21) | (Header[7] << 14) | (Header[8] << 7) | Header[9]; }
				return null;
			}
		}

		/// <summary>
		/// Gets the offset of the optional V2 padding which is immediately after the last V2 frame.
		/// </summary>
		public int? PaddingOffset
		{
			get { return V2Found ? Header.Length + _frames.Sum(f => f.Header.Length + f.Data.Length) : (int?)null; }
		}

		/// <summary>
		/// Gets the length of the V2 padding.
		/// </summary>
		public int? PaddingLength
		{
			get
			{
				int end = AudioOffset ?? FileLength - (V1Found ? V1TagLength : 0);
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
		/// Adds an <see cref="ID3Frame"/> to the frame collection.
		/// </summary>
		/// <param name="frame">The frame to add.</param>
		/// <returns>The new frame count.</returns>
		public int AddFrame(ID3Frame frame)
		{
			_frames.Add(frame);
			return _frames.Count;
		}

		/// <summary>
		/// Removes a <see cref="ID3Frame"/> from the frame collection.
		/// </summary>
		/// <param name="frame">The frame to remove.</param>
		/// <returns>True if the frame was removed, false if not found.</returns>
		public bool RemoveFrame(ID3Frame frame)
		{
			return _frames.Remove(frame);
		}

		/// <summary>
		/// Parses an ID3 v2.x and V1.x tagged file and extracts important information that defines
		/// the offsets and lengths of the headers, frames and data within the file.
		/// </summary>
		/// <param name="file">The <see cref="FileInfo"/> object of the file to be parsed.</param>
		/// <returns>An ID3File object reference.</returns>
		/// <exception cref="NotSupportedException">Thrown if an ID3 tag is found with any advanced features
		/// or formatting that is complicated for this utiltiy class to parse.</exception>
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
				if (file.Length >= V1TagLength)
				{
					fs.Seek(-V1TagLength, SeekOrigin.End);
					var v1buff = Read(fs, V1TagLength);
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
					if (f.MajorVersion < 2 || f.MajorVersion > 4)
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
						frame.Data = new byte[frame.DataLength];
						Read(fs, frame.Data);
						f.AddFrame(frame);
					}
					// The search for audio data begins after the tag
					// (after the header, frames and any padding).
					fs.Position = V2HeaderLength + f.V2Size.Value;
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
				while (fs.Position < (file.Length - 1 - (f.V1Found ? V1TagLength : 0)))
				{
					byte b1 = (byte)fs.ReadByte();
					if (b1 == 0xff)
					{
						byte b2 = (byte)fs.ReadByte();
						if ((b2 & 0xe0) == 0xe0)
						{
							f.AudioOffset = (int)(fs.Position - 2);
							f.AudioLength = (int)file.Length - f.AudioOffset.Value - (f.V1Found ? V1TagLength : 0);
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
		/// Updates the original file that was parsed to create this ID3File instance.
		/// The tag, frames, padding and audio data are written with all sizes and
		/// offsets guaranteed to be correct according to the ID3 standards.
		/// </summary>
		/// <param name="requestPadding">The approximate amount of padding that will be
		/// added after the frames and before the audio data. The value may be rounded
		/// so that the audio data following the padding is written at a position that
		/// is on a quad-word (a multiple of 16). The default value is 1024.
		/// </param>
		/// <param name="updateTag">A <see cref="ID3UpdateTags"/> enumeration value specifying which
		/// tags will be written to the updated file. the default value is <see cref="ID3UpdateTags.Preserve"/>.</param>
		/// <exception cref="InvalidOperationException">Thrown if the last write timestamp
		/// of the original file has been modified since it was parsed, also known as a
		/// <i>concurrency</i> failure.</exception>
		public void UpdateNormalized(int requestPadding = 1024, ID3UpdateTags updateTag = ID3UpdateTags.V2Only)
		{
			bool writeV2 = V2Found && (updateTag == ID3UpdateTags.V2Only || updateTag == ID3UpdateTags.V2andV1 || updateTag == ID3UpdateTags.Preserve);
			bool writeV1 = V1Found && (updateTag == ID3UpdateTags.V1Only || updateTag == ID3UpdateTags.V2andV1 || updateTag == ID3UpdateTags.Preserve);
			var info = new FileInfo(FullName);
			if (info.LastWriteTimeUtc != ModifiedTime)
			{
				throw new InvalidOperationException("File modified timestamp has changed");
			}
			using (var ms = new MemoryStream(FileLength))
			{
				using (var fs = new FileStream(FullName, FileMode.Open, FileAccess.Read))
				{
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					// Write the optional V2 header, frames and a
					// padding length that rounds the following data
					// up to a quad-word boundary.
					//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
					if (writeV2)
					{
						ms.Write(Header, 0, 6);
						int rem = PaddingOffset.Value % 16;
						int padlen = requestPadding + 16 - rem;
						int savesize = PaddingOffset.Value + padlen - V2HeaderLength;
						var sizebuff = new byte[4];
						sizebuff[3] = (byte)(savesize & 0x7f);
						sizebuff[2] = (byte)((savesize >> 7) & 0x7f);
						sizebuff[1] = (byte)((savesize >> 14) & 0x7f);
						sizebuff[0] = (byte)((savesize >> 21) & 0x7f);
						ms.Write(sizebuff, 0, 4);
						foreach (var frame in Frames)
						{
							ms.Write(frame.Header, 0, frame.Header.Length);
							ms.Write(frame.Data, 0, frame.Data.Length);
						}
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
						fs.Seek(-V1TagLength, SeekOrigin.End);
						fs.CopyTo(ms);
					}
				}
				File.WriteAllBytes(FullName, ms.ToArray());
			}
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
			if (V2Found)
			{
				int afterSize = V2Size.Value + V2HeaderLength;
				lines.Add($"ID3 2.{MajorVersion}.{MinorVersion} Size Raw {Header[6]:x2}{Header[7]:x2}{Header[8]:x2}{Header[9]:x2} Size {V2Size:x4} ({V2Size}) AfterSize {afterSize:x4} ({afterSize})");
                foreach (var frame in _frames)
				{
					string sfx1 = frame.Data.Length > MaxHexDump ? "\u2026" : "";
					lines.Add($"  {frame.Dump()} {DumpHex(frame.Data, MaxHexDump)}{sfx1}");
					lines.Add($"                                   {DumpChars(frame.Data, MaxHexDump)}");
				}
				lines.Add($"Padding Offset {PaddingOffset:x4} ({PaddingOffset}) Length {PaddingLength:x4} ({PaddingLength})");
                int gap = V2Found && AudioOffset.HasValue ? AudioOffset.Value - V2Size.Value - V2HeaderLength : 0;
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
				int v1off = FileLength - V1TagLength;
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

		#endregion
	}
}
