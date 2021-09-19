using System;
using System.IO;
using System.Xml.Serialization;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A very simple utility class that puts and gets xml serialized objects using
	/// a temp folder as the backing store.
	/// </summary>
	public static class SimpleFileCache
	{
		public static void Put<T>(string key, T value) where T : class
		{
			var ser = new XmlSerializer(typeof(T));
			using (var stream = new FileStream(Path.Combine(CacheDir.FullName, key + ".xml"), FileMode.Create, FileAccess.Write))
			{
				ser.Serialize(stream, value);
			}
		}

		public static T Get<T>(string key, int expireMinutes) where T : class
		{
			string filename = Path.Combine(CacheDir.FullName, key + ".xml");
			var info = new FileInfo(filename);
			if (!info.Exists) return null;
			if (DateTime.Now.Subtract(info.LastWriteTime).TotalMinutes > expireMinutes) return null;
			var ser = new XmlSerializer(typeof(T));
			using (var stream = new FileStream(filename, FileMode.Open, FileAccess.Read))
			{
				return (T)ser.Deserialize(stream);
			}
		}

		static DirectoryInfo _cacheDir;
		static DirectoryInfo CacheDir
		{
			get
			{
				if (_cacheDir == null)
				{
					string name = Path.Combine(Path.GetTempPath(), "_simple_cache");
					_cacheDir = new DirectoryInfo(name);
					if (!_cacheDir.Exists)
					{
						_cacheDir.Create();
					}
				}
				return _cacheDir;
			}
		}
	}
}
