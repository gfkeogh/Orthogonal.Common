using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orthogonal.Common.Basic;

namespace Orthogonal.Common.Basic.UnitTests
{
	[TestClass]
	public class ID3Tests : FixtureBase
	{
		const int AudioLength = 4596;

		[TestMethod]
		public void ID3_010_Load_Audio()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\audio.mp3")));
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
		public void ID3_020_Load_Audio_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\audio-v1.mp3")));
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
		public void ID3_030_Load_V2_Audio()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\v2-audio.mp3")));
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
		public void ID3_040_Load_V2_Audio_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\v2-audio-v1.mp3")));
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

		[TestMethod]
		public void ID3_050_Load_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\v1.mp3")));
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
		public void ID3_060_Load_V2()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\v2.mp3")));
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
		public void ID3_070_Load_V2_V1()
		{
			var file = ID3File.Parse(new FileInfo(Resolve(@"..\..\data\v2-v1.mp3")));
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
		public void ID3_200_Write()
		{
			File.Copy(Resolve(@"..\..\data\v2-audio-v1.mp3"), Resolve(@"data\_v2-audio-v1.mp3"), true);
			var file = ID3File.Parse(new FileInfo(Resolve(@"data\_v2-audio-v1.mp3")));
			Trace(file.Dump());
			var band = file.Frames.Single(f => f.Id == "TPE2");
			Assert.IsTrue(file.V1Found);
			Assert.IsTrue(file.V2Found);
			file.RemoveFrame(band);
			file.UpdateNormalized(8192, ID3UpdateTags.Preserve);
			file = ID3File.Parse(new FileInfo(Resolve(@"data\_v2-audio-v1.mp3")));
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
			Assert.AreEqual(8208, file.PaddingLength);
			Assert.AreEqual(320, file.PaddingOffset);
			Assert.AreEqual(8518, file.V2Size);
			Assert.AreEqual(8528, file.AudioOffset);
			Assert.AreEqual(AudioLength, file.AudioLength);
			Assert.AreEqual(17, file.Frames.Count());
		}
	}
}
