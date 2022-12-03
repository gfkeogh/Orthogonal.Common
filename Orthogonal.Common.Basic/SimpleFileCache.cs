using System;
using System.IO;
using System.Xml.Serialization;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A simple utility class that uses a temp folder as a cache for XML serialized objects.
	/// </summary>
	/// <remarks>
	/// This is a very simplistic class, created for internal use in a few projects. You would prefer
	/// to find a professional implementation of a caching algorithm. As a challenge, you could
	/// derive a suitable class from the abstract <c>System.Runtime.Caching.ObjectCache</c> class
	/// (although there are a lot of methods to override, so it could be hard work).
	/// Note also that this class uses XML serialization, which can crash if the object being
	/// processed is a graph of objects that contains circular references.
	/// </remarks>
	public static class SimpleFileCache
	{
		/// <summary>
		/// Puts an object into the cache.
		/// </summary>
		/// <typeparam name="T">The type of object being stored.</typeparam>
		/// <param name="key">The unique key that identifies an object in the cache.</param>
		/// <param name="value">The object of type <typeparamref name="T"/> to be stored in the cache.</param>
		public static void Put<T>(string key, T value) where T : class
		{
			var ser = new XmlSerializer(typeof(T));
			using (var stream = new FileStream(Path.Combine(CacheDir.FullName, key + ".xml"), FileMode.Create, FileAccess.Write))
			{
				ser.Serialize(stream, value);
			}
		}

		/// <summary>
		/// Attempts to get an object from the cache if it is not older than a specified expiry time in minutes.
		/// </summary>
		/// <typeparam name="T">The type of object to be retrieved from the cache.</typeparam>
		/// <param name="key">The unique key that identifies an object in the cache.</param>
		/// <param name="expireMinutes">The expiry minits of the cached object. If the object has been in the
		/// cache for longer than the specified number of minutes then it is considered <i>expired</i>
		/// and will not be retrieved.</param>
		/// <returns>A object of type <typeparamref name="T"/> if it exists in the cache with the specified
		/// <paramref name="key"/> and it was not cached more than <paramref name="expireMinutes"/> minutes ago.</returns>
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
