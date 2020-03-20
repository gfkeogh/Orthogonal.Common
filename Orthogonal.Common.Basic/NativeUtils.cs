using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A static set of utility methods over native API functions.
	/// </summary>
	public static class NativeUtils
	{
		/// <summary>
		/// Gets a pseudo-sequential Guid.
		/// </summary>
		public static Guid NextSequentialGuid()
		{
			NativeMethods.UuidCreateSequential(out Guid g);
			return g;
		}

		/// <summary>
		/// Converts a long byte size value to a display format used by the Windows Shell.
		/// </summary>
		public static string ToShellSize(long fileSize)
		{
			var sb = new StringBuilder(16) { Length = 16 };
			NativeMethods.StrFormatByteSize(fileSize, sb, sb.Length);
			return sb.ToString().Trim();
		}

		/// <summary>
		/// Gets Windows Shell information about a file extension via the
		/// <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/bb762179(v=vs.85).aspx">ShGetFileInfo</a>
		/// Win32 API function.
		/// </summary>
		/// <param name="filename">The file name to process. Only the file's extension is used.</param>
		/// <returns>A <see cref="ShellFileInfo"/> object containing the display name and large and small
		/// icons associated with the <paramref name="filename"/>. The returned object implements
		/// <see cref="IDisposable"/> and must be disposed in a timely manner by the caller to release
		/// any Icon resources it contains when they are no longer needed.</returns>
		public static ShellFileInfo GetShellFileInfo(string filename)
		{
			SHFILEINFO shinfo = new SHFILEINFO();
			Icon small = null;
			Icon large = null;
			string typeName = null;
			if (NativeMethods.SHGetFileInfo(filename, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_TYPENAME | SHGFI_USEFILEATTRIBUTES | SHGFI_ICON | SHGFI_SMALLICON))
			{
				if (shinfo.hIcon != IntPtr.Zero)
				{
					small = (Icon)Icon.FromHandle(shinfo.hIcon).Clone();
					NativeMethods.DestroyIcon(shinfo.hIcon);
				}
				if (typeName == null)
				{
					typeName = shinfo.szTypeName;
				}
			}
			if (NativeMethods.SHGetFileInfo(filename, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_TYPENAME | SHGFI_USEFILEATTRIBUTES | SHGFI_ICON | SHGFI_LARGEICON))
			{
				if (shinfo.hIcon != IntPtr.Zero)
				{
					large = (Icon)Icon.FromHandle(shinfo.hIcon).Clone();
					NativeMethods.DestroyIcon(shinfo.hIcon);
				}
				if (typeName == null)
				{
					typeName = shinfo.szTypeName;
				}
			}
			return new ShellFileInfo(small, large, typeName);
		}

		public const int SHGFI_ICON = 0x000000100;
		public const int SHGFI_TYPENAME = 0x000000400;
		public const int SHGFI_LARGEICON = 0x000000000;
		public const int SHGFI_SMALLICON = 0x000000001;
		public const int SHGFI_USEFILEATTRIBUTES = 0x000000010;

	}
}
