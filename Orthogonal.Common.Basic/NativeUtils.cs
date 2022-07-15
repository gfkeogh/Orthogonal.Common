using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A static set of utility methods over native API functions.
	/// </summary>
	public static class NativeUtils
	{
		/// <summary>
		/// Generates a <a href="https://en.wikipedia.org/wiki/Universally_unique_identifier#Version_1_(date-time_and_MAC_address)" target="_blank">Type-1</a>
		/// Guid. On Windows, rapidly generated sets of Type-1 Guids contain sequences of bytes that follow incrementing numerical patterns.
		/// The Guids are therefore not sparsely distributed in 128-bit space. The correlated nature of Type-1 Guids can make them useful
		/// in certain applications, such as database keys.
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

		// See Win32 API function SHGetFileInfo https://docs.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow"

		const int SHGFI_ICON = 0x000000100;
		const int SHGFI_TYPENAME = 0x000000400;
		const int SHGFI_LARGEICON = 0x000000000;
		const int SHGFI_SMALLICON = 0x000000001;
		const int SHGFI_USEFILEATTRIBUTES = 0x000000010;

	}

	/// <summary>
	/// Information returned by the <see cref="NativeUtils.GetShellFileInfo"/> method.
	/// This class is disposable as it may contain <see cref="Icon"/> resources.
	/// </summary>
	public sealed class ShellFileInfo : IDisposable
	{
		public ShellFileInfo(Icon smallIcon, Icon largeIcon, string typeName)
		{
			this.SmallIcon = smallIcon;
			this.LargeIcon = largeIcon;
			this.TypeName = typeName;
		}
		/// <summary>
		/// An optional small <see cref="Icon"/> if one is associated with the file name.
		/// </summary>
		public Icon SmallIcon { get; private set; }
		/// <summary>
		/// An optional large <see cref="Icon"/> if one is associated with the file name.
		/// </summary>
		public Icon LargeIcon { get; private set; }
		/// <summary>
		/// <para>The Windows Shell descriptive name for the file type.</para>
		/// <para>
		/// Note that in library version 1.5.19 this property was renamed. In earlier versions it was
		/// called <c>DisplayName</c>, and it always returned a null string due to a bug caused by a
		/// mixup in the <i>Display</i> name and the <i>Type</i> name. This renamed property now
		/// correctly returns the <i>Type</i> name which is a useful value which is seen in the Windows
		/// Explorer file list <c>Type</c> column.
		/// </para>
		/// </summary>
		public string TypeName { get; private set; }

		public void Dispose()
		{
			SmallIcon?.Dispose();
			LargeIcon?.Dispose();
		}
	}
}