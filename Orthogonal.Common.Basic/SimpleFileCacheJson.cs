using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A clone of the old and simple <see cref="SimpleFileCache"/> class that uses JSON serialization
	/// instead and has an option set to allow processing of an object graph that might contain
	/// circular references.
	/// </summary>
	public static class SimpleFileCacheJson
	{
		static readonly JsonSerializerOptions options = new JsonSerializerOptions() { WriteIndented = true, ReferenceHandler =  ReferenceHandler.Preserve };

		/// <summary>
		/// Puts an object into the cache.
		/// </summary>
		/// <typeparam name="T">The type of object being stored.</typeparam>
		/// <param name="key">The unique key that identifies an object in the cache.</param>
		/// <param name="value">The object of type <typeparamref name="T"/> to be stored in the cache.</param>
		public static void Put<T>(string key, T value) where T : class
		{
			using (var stream = new FileStream(Path.Combine(CacheDir.FullName, key + ".json"), FileMode.Create, FileAccess.Write))
			{
				JsonSerializer.Serialize(stream, value, options);
			}
		}

		/// <summary>
		/// Attempts to get an object from the cache if it is not older than a specified expiry time in minutes.
		/// </summary>
		/// <typeparam name="T">The type of object to be retrieved from the cache.</typeparam>
		/// <param name="key">The unique key that identifies an object in the cache.</param>
		/// <param name="expireMinutes">The expiry minutes of the cached object. If the object has been in the
		/// cache for longer than the specified number of minutes then it is considered <i>expired</i>
		/// and will not be retrieved.</param>
		/// <returns>A object of type <typeparamref name="T"/> if it exists in the cache with the specified
		/// <paramref name="key"/> and it was not cached more than <paramref name="expireMinutes"/> minutes ago.</returns>
		public static T Get<T>(string key, int expireMinutes) where T : class
		{
			string filename = Path.Combine(CacheDir.FullName, key + ".json");
			var info = new FileInfo(filename);
			if (!info.Exists) return null;
			if (DateTime.Now.Subtract(info.LastWriteTime).TotalMinutes > expireMinutes) return null;
			using (var stream = new FileStream(filename, FileMode.Open, FileAccess.Read))
			{
				return JsonSerializer.Deserialize<T>(stream, options);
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
