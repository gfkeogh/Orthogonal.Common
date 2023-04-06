using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic.ID3;

namespace Orthogonal.Common.Basic.UnitTests48
{
	[TestClass]
	public class ID3Tests : FixtureBase
	{
		const int AudioLength = 4596;

		[TestMethod]
		public void T010_Load_Audio()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\audio.mp3")));
			Trace(file.Dump());
			Assert.IsFalse(file.V1Found);
			Assert.IsFalse(file.V2Found);
			Assert.IsNull(file.Header);
			Assert.IsNull(file.IsExperimental);
			Assert.IsNull(file.IsExtended);
			Assert.IsNull(file.IsUnsynch);
			Assert.IsNull(file.MajorVersion);
			Assert.IsNull(file.MinorVersion);
			Assert.IsNull(file.PaddingLength);
			Assert.IsNull(file.PaddingOffset);
			Assert.IsNull(file.V2Size);
			Assert.AreEqual(0, file.AudioOffset);
			Assert.AreEqual(AudioLength, file.AudioLength);
			Assert.AreEqual(0, file.Frames.Count());
		}

		[TestMethod]
		public void T020_Load_Audio_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\audio-v1.mp3")));
			Trace(file.Dump());
			Assert.IsTrue(file.V1Found);
			Assert.IsFalse(file.V2Found);
			Assert.IsNull(file.Header);
			Assert.IsNull(file.IsExperimental);
			Assert.IsNull(file.IsExtended);
			Assert.IsNull(file.IsUnsynch);
			Assert.IsNull(file.MajorVersion);
			Assert.IsNull(file.MinorVersion);
			Assert.IsNull(file.PaddingLength);
			Assert.IsNull(file.PaddingOffset);
			Assert.IsNull(file.V2Size);
			Assert.AreEqual(0, file.AudioOffset);
			Assert.AreEqual(AudioLength, file.AudioLength);
			Assert.AreEqual(0, file.Frames.Count());
		}

		[TestMethod]
		public void T030_Load_V2_Audio()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\v2-audio.mp3")));
			Trace(file.Dump());
			Assert.IsFalse(file.V1Found);
			Assert.IsTrue(file.V2Found);
			Assert.IsNotNull(file.Header);
			Assert.AreEqual(false, file.IsExperimental);
			Assert.AreEqual(false, file.IsExtended);
			Assert.AreEqual(false, file.IsUnsynch);
			Assert.IsNull(file.IsCompressed);
			Assert.AreEqual((byte)3, file.MajorVersion);
			Assert.AreEqual((byte)0, file.MinorVersion);
			Assert.AreEqual(497, file.PaddingLength);
			Assert.AreEqual(335, file.PaddingOffset);
			Assert.AreEqual(822, file.V2Size);
			Assert.AreEqual(832, file.AudioOffset);
			Assert.AreEqual(AudioLength, file.AudioLength);
			Assert.AreEqual(18, file.Frames.Count());
		}

		[TestMethod]
		public void T040_Load_V2_Audio_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\v2-audio-v1.mp3")));
			Trace(file.Dump());
			Assert.IsTrue(file.V1Found);
			Assert.IsTrue(file.V2Found);
			Assert.IsNotNull(file.Header);
			Assert.AreEqual(false, file.IsExperimental);
			Assert.AreEqual(false, file.IsExtended);
			Assert.AreEqual(false, file.IsUnsynch);
			Assert.IsNull(file.IsCompressed);
			Assert.AreEqual((byte)3, file.MajorVersion);
			Assert.AreEqual((byte)0, file.MinorVersion);
			Assert.AreEqual(497, file.PaddingLength);
			Assert.AreEqual(335, file.PaddingOffset);
			Assert.AreEqual(822, file.V2Size);
			Assert.AreEqual(832, file.AudioOffset);
			Assert.AreEqual(AudioLength, file.AudioLength);
			Assert.AreEqual(18, file.Frames.Count());
		}

		const byte EncAscii = 0;
		const byte EncUnicode = 1;

		[TestMethod]
		public void T042_Read_Text_Frames()
		{
			ID3File file = ID3File.Parse(new FileInfo(Resolve(@"data\text-frames-ascii.mp3")));
			var lines = NiceFormatter.Tablize(file.Frames);
			Trace(string.Join(Environment.NewLine, lines));

			ID3Frame frame = file.Frames.First(f => f.Id == "TIT2");
			Assert.AreEqual("The ASCII Title", frame.Text);
			Assert.AreEqual(EncAscii, frame.TextEncoding);
			Assert.IsNull(frame.Description);
			Assert.IsNull(frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "USER");
			Assert.AreEqual("English user frame", frame.Text);
			Assert.AreEqual(EncAscii, frame.TextEncoding);
			Assert.IsNull(frame.Description);
			Assert.AreEqual("eng", frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "TXXX");
			Assert.AreEqual("Txxx Text", frame.Text);
			Assert.AreEqual(EncAscii, frame.TextEncoding);
			Assert.AreEqual("Txxx Description", frame.Description);
			Assert.IsNull(frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "COMM");
			Assert.AreEqual("Comm Text", frame.Text);
			Assert.AreEqual(EncAscii, frame.TextEncoding);
			Assert.AreEqual("Comm Description", frame.Description);
			Assert.AreEqual("eng", frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "WOAR");
			Assert.AreEqual("http://www.woar", frame.Text);
			Assert.IsNull(frame.TextEncoding);
			Assert.IsNull(frame.Description);
			Assert.IsNull(frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "WXXX");
			Assert.AreEqual("http://www.wxxx", frame.Text);
			Assert.AreEqual(EncAscii, frame.TextEncoding);
			Assert.AreEqual("Wxxx Desc", frame.Description);
			Assert.IsNull(frame.TextLanguage);

			file = ID3File.Parse(new FileInfo(Resolve(@"data\text-frames-unicode.mp3")));
			lines = NiceFormatter.Tablize(file.Frames);
			Trace(string.Join(Environment.NewLine, lines));

			frame = file.Frames.First(f => f.Id == "TIT2");
			Assert.AreEqual("The ΑΒΓΔ Title", frame.Text);
			Assert.AreEqual(EncUnicode, frame.TextEncoding);
			Assert.IsNull(frame.Description);
			Assert.IsNull(frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "USER");
			Assert.AreEqual("Россия user frame", frame.Text);
			Assert.AreEqual(EncUnicode, frame.TextEncoding);
			Assert.IsNull(frame.Description);
			Assert.AreEqual("rus", frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "TXXX");
			Assert.AreEqual("Кошка Text", frame.Text);
			Assert.AreEqual(EncUnicode, frame.TextEncoding);
			Assert.AreEqual("Кошка Desc", frame.Description);
			Assert.IsNull(frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "COMM");
			Assert.AreEqual("Αγάπη Text", frame.Text);
			Assert.AreEqual(EncUnicode, frame.TextEncoding);
			Assert.AreEqual("Αγάπη Desc", frame.Description);
			Assert.AreEqual("gre", frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "WOAR");
			Assert.AreEqual("http://www.woar.ascii.com", frame.Text);
			Assert.IsNull(frame.TextEncoding);
			Assert.IsNull(frame.Description);
			Assert.IsNull(frame.TextLanguage);

			frame = file.Frames.First(f => f.Id == "WXXX");
			Assert.AreEqual("http://www.dog.com", frame.Text);
			Assert.AreEqual(EncUnicode, frame.TextEncoding);
			Assert.AreEqual("Собака Desc", frame.Description);
			Assert.IsNull(frame.TextLanguage);
		}

		[TestMethod]
		public void T044_Upsert_Frames()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\audio.mp3")));
			file.Frames.Clear();
			file.UpsertTextFrame("TIT2", 0, 0, null, null, "The ASCII Song Title");
			file.UpsertTextFrame("TPE1", 0, 0, null, null, "Greek ΑΒΓΔ Artist");
			file.UpsertTextFrame("USER", 0, 0, "eng", null, "English ASCII User");
			file.UpsertTextFrame("USER", 0, 0, "gre", null, "Greek ΑΒΓΔ User", true);
			file.UpsertTextFrame("TXXX", 0, 0, null, "Asc Desc", "English ASCII UserText");
			file.UpsertTextFrame("TXXX", 0, 0, null, "Asc Desc", "Greek ΑΒΓΔ UserText", true);
			file.UpsertTextFrame("TXXX", 0, 0, null, "ΑΒΓΔ Desc", "Asc UserText", true);
			file.UpsertTextFrame("COMM", 0, 0, "eng", "Asc Cmnt", "English ASCII Comment");
			file.UpsertTextFrame("COMM", 0, 0, "gre", "Asc Cmnt", "Greek ΑΒΓΔ Comment", true);
			file.UpsertTextFrame("COMM", 0, 0, "gre", "ΑΒΓΔ Cmnt", "Asc Comment", true);
			file.UpsertTextFrame("WPUB", 0, 0, null, null, "http://www.pub.com");
			file.UpsertTextFrame("WXXX", 0, 0, null, "Asc Desc", "http://www.urltext.ascii.com");
			file.UpsertTextFrame("WXXX", 0, 0, null, "Кошка Desc", "http://www.urltext.unicode.com");
			file.UpsertTextFrame("TRCK", 0, 0, null, null, "11/33");

			var db = new ID3DataBuilder();
			db.AddAscEnc();
			db.AddAscText("application/octet-stream\0");
			db.AddAscText("C:\\temp\\memdump.bin\0");
			db.AddByte(0x33);
			db.Addbuff(Enumerable.Repeat((byte)0xee, 16).ToArray());
			file.UpsertFrame("GEOB", 0, 0, db.ToData());

			db.Clear();
			db.AddAscEnc();
			db.AddAscText("image/png\0");
			db.AddByte((byte)ID3PictureType.Cover_Front);
			db.AddAscText("Front cover\0");
			db.Addbuff(File.ReadAllBytes(Resolve(@"data\pic16.png")));
			file.UpsertFrame("APIC", 0, 0, db.ToData());

			db.Clear();
			db.AddUniEnc();
			db.AddAscText("image/png\0");
			db.AddByte((byte)ID3PictureType.Cover_Back);
			db.AddUniText("Back Αγάπη cover\0");
			db.Addbuff(File.ReadAllBytes(Resolve(@"data\pic16.png")));
			file.UpsertFrame("APIC", 0, 0, db.ToData(), true);

			file.UpdateNormalized(updateTag: ID3UpdateTags.V2andV1);

			file = ID3File.Parse(new FileInfo(Resolve(@"data\audio.mp3")));
			Trace(file.Dump());
			PrintFrames(file);
			var pics = file.Frames.Where(f => f.Id == "APIC").Select(p => p.Picture).ToArray();
			Assert.AreEqual("image/png", pics[0].MimeType);
			Assert.AreEqual("Front cover", pics[0].Description);
			Assert.AreEqual(939, pics[0].PictureData.Length);
			Assert.AreEqual("image/png", pics[1].MimeType);
			Assert.AreEqual(939, pics[1].PictureData.Length);
			Assert.AreEqual("Back Αγάπη cover", pics[1].Description);
		}

		void PrintFrames(ID3File file)
		{
			var rows = file.Frames.Select(f => new { f.Offset, f.Id, f.Flag1, f.Flag2, f.DataLength, f.TextEncoding, f.TextLanguage, f.Description, f.Text });
			foreach (string line in NiceFormatter.Tablize(rows))
			{
				Trace(line);
			}
		}

		[TestMethod]
		public void T050_Load_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\v1.mp3")));
			Trace(file.Dump());
			Assert.IsTrue(file.V1Found);
			Assert.IsFalse(file.V2Found);
			Assert.IsNull(file.Header);
			Assert.IsNull(file.IsExperimental);
			Assert.IsNull(file.IsExtended);
			Assert.IsNull(file.IsUnsynch);
			Assert.IsNull(file.IsCompressed);
			Assert.IsNull(file.MajorVersion);
			Assert.IsNull(file.MinorVersion);
			Assert.IsNull(file.PaddingLength);
			Assert.IsNull(file.PaddingOffset);
			Assert.IsNull(file.V2Size);
			Assert.IsNull(file.AudioOffset);
			Assert.IsNull(file.AudioLength);
			Assert.AreEqual(0, file.Frames.Count());
		}

		[TestMethod]
		public void T060_Load_V2()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\v2.mp3")));
			Trace(file.Dump());
			Assert.IsFalse(file.V1Found);
			Assert.IsTrue(file.V2Found);
			Assert.IsNotNull(file.Header);
			Assert.AreEqual(false, file.IsExperimental);
			Assert.AreEqual(false, file.IsExtended);
			Assert.AreEqual(false, file.IsUnsynch);
			Assert.IsNull(file.IsCompressed);
			Assert.AreEqual((byte)3, file.MajorVersion);
			Assert.AreEqual((byte)0, file.MinorVersion);
			Assert.AreEqual(497, file.PaddingLength);
			Assert.AreEqual(335, file.PaddingOffset);
			Assert.AreEqual(822, file.V2Size);
			Assert.IsNull(file.AudioOffset);
			Assert.IsNull(file.AudioLength);
			Assert.AreEqual(18, file.Frames.Count());
		}

		[TestMethod]
		public void T070_Load_V2_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\v2-v1.mp3")));
			Trace(file.Dump());
			Assert.IsTrue(file.V1Found);
			Assert.IsTrue(file.V2Found);
			Assert.IsNotNull(file.Header);
			Assert.AreEqual(false, file.IsExperimental);
			Assert.AreEqual(false, file.IsExtended);
			Assert.AreEqual(false, file.IsUnsynch);
			Assert.IsNull(file.IsCompressed);
			Assert.AreEqual((byte)3, file.MajorVersion);
			Assert.AreEqual((byte)0, file.MinorVersion);
			Assert.AreEqual(497, file.PaddingLength);
			Assert.AreEqual(335, file.PaddingOffset);
			Assert.AreEqual(822, file.V2Size);
			Assert.IsNull(file.AudioOffset);
			Assert.IsNull(file.AudioLength);
			Assert.AreEqual(18, file.Frames.Count());
		}

		[TestMethod]
		public void T200_Write()
		{
			File.Copy(Resolve(@"data\v2-audio-v1.mp3"), Resolve(@"data\v2-audio-v1-write.mp3"), true);
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\v2-audio-v1-write.mp3")));
			Trace(file.Dump());
			var band = file.Frames.Single(f => f.Id == "TPE2");
			Assert.IsTrue(file.V1Found);
			Assert.IsTrue(file.V2Found);
			file.Frames.Remove(band);
			file.UpdateNormalized(8192, ID3UpdateTags.Preserve);
			file = ID3File.Parse(new FileInfo(Resolve(@"data\v2-audio-v1-write.mp3")));
			Trace(file.Dump());
			Assert.IsTrue(file.V1Found);
			Assert.IsTrue(file.V2Found);
			Assert.IsNotNull(file.Header);
			Assert.AreEqual(false, file.IsExperimental);
			Assert.AreEqual(false, file.IsExtended);
			Assert.AreEqual(false, file.IsUnsynch);
			Assert.IsNull(file.IsCompressed);
			Assert.AreEqual((byte)3, file.MajorVersion);
			Assert.AreEqual((byte)0, file.MinorVersion);
			Assert.AreEqual(8224, file.PaddingLength);
			Assert.AreEqual(320, file.PaddingOffset);
			Assert.AreEqual(8534, file.V2Size);
			Assert.AreEqual(8544, file.AudioOffset);
			Assert.AreEqual(AudioLength, file.AudioLength);
			Assert.AreEqual(17, file.Frames.Count());
		}
	}
}
