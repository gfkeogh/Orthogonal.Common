using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace Orthogonal.Common.Basic
{
	internal static class NativeMethods
	{
		[SuppressUnmanagedCodeSecurity]
		[DllImport("rpcrt4.dll", SetLastError = true)]
		public static extern int UuidCreateSequential(out Guid value);

		[DllImport("Shlwapi.dll", CharSet = CharSet.Auto)]
		public static extern long StrFormatByteSize(
			long fileSize,
			[MarshalAs(UnmanagedType.LPWStr)] StringBuilder buffer,
			int bufferSize
		);

		[DllImport("shell32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool SHGetFileInfo(
			[MarshalAs(UnmanagedType.LPWStr)] string pszPath,
			uint dwFileAttributes,
			ref SHFILEINFO psfi,
			uint cbSizeFileInfo,
			uint uFlags
		);

		[DllImport("User32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool DestroyIcon(IntPtr hIcon);

		[DllImport("kernel32.dll", SetLastError = true, CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Auto)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool CloseHandle(IntPtr hObject);

		[DllImport("mscoree.dll")]
		public static extern bool StrongNameKeyGen(
			[MarshalAs(UnmanagedType.LPWStr)]string wszKeyContainer,
			int dwFlags,
			[Out]out IntPtr ppbKeyBlob,
			[Out]out long pcbKeyBlob
		);

		[DllImport("mscoree.dll")]
		public extern static void StrongNameFreeBuffer(IntPtr pbMemory);

		[DllImport("mscoree.dll")]
		public extern static int StrongNameErrorInfo();
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct SHFILEINFO
	{
		public IntPtr hIcon;
		public IntPtr iIcon;
		public int dwAttributes;
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
		public string szDisplayName;
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
		public string szTypeName;
	};
}
