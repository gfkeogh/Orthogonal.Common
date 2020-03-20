using System;
using System.Drawing;

namespace Orthogonal.Common.Basic
{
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
			if (SmallIcon != null)
			{
				SmallIcon.Dispose();
				SmallIcon = null;
			}
			if (LargeIcon != null)
			{
				LargeIcon.Dispose();
				LargeIcon = null;
			}
		}
	}
}
