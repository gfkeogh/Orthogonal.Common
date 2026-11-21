using System;
using System.IO;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// <para>
	/// A simple utility class that uses a temp folder as a cache for strings.
	/// </para>
	/// <para>
	/// NOTE: Two versions of this class used to exist, one for objects serialized as
	/// XML and one for JSON. Having this tiny library depend on a JSON library was a
	/// heavyweight burder and caused version clashes with calling apps, so this class
	/// remains and it simply saves and restores plain strings. It's the callers job
	/// to perform the serialization.
	/// </para>
	/// </summary>
	/// <remarks>
	/// This is a very simplistic class, created for internal use in a few projects. You would prefer
	/// to find a professional implementation of a caching algorithm. As a challenge, you could
	/// derive a suitable class from the abstract <c>System.Runtime.Caching.ObjectCache</c> class
	/// (although there are a lot of methods to override, so it could be hard work).
	/// </remarks>
	public static class SimpleFileCache
	{
		/// <summary>
		/// Puts a string into the cache.
		/// </summary>
		/// <param name="key">The unique key that identifies the string in the cache.</param>
		/// <param name="value">The string to be stored in the cache. A null value causes any
		/// existing cached item with the key to be deleted.</param>
		public static void Put(string key, string value)
		{
			key = SafeKey(key);
			string filename = Path.Combine(CacheDir.FullName, key + ".sertext");
			if (value == null)
			{
				if (File.Exists(filename))
				{
					File.Delete(filename);
				}
			}
			else
			{
				File.WriteAllText(filename, value);
			}
		}

		/// <summary>
		/// Attempts to get a string from the cache if it is not older than a specified expiry time in minutes.
		/// </summary>
		/// <param name="key">The unique key that identifies the string in the cache.</param>
		/// <param name="expireMinutes">The expiry minutes of the cached object. If the object has been in the
		/// cache for longer than the specified number of minutes then it is considered <i>expired</i>
		/// and will not be retrieved.</param>
		/// <returns>A string if it exists in the cache with the specified <paramref name="key"/> and it was not
		/// cached more than <paramref name="expireMinutes"/> minutes ago.</returns>
		public static string Get(string key, int expireMinutes)
		{
			key = SafeKey(key);
			string filename = Path.Combine(CacheDir.FullName, key + ".sertext");
			var info = new FileInfo(filename);
			if (!info.Exists) return null;
			if (DateTime.UtcNow.Subtract(info.LastWriteTimeUtc).TotalMinutes > expireMinutes) return null;
			return File.ReadAllText(filename);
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

		static string SafeKey(string key)
		{
			if (string.IsNullOrWhiteSpace(key)) throw new ArgumentNullException(nameof(key));
			foreach (char c in Path.GetInvalidFileNameChars())
			{
				key = key.Replace(c, '_');
			}
			return key;
		}
	}
}
