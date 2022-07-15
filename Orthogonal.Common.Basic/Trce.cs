using System;
using System.Diagnostics;
using System.Globalization;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// A simple static class that displays nested trace output. <i>This very old class has been in the
	/// library since Framework 1.0</i>.
	/// </summary>
	public sealed class Trce
	{
		public static bool active = true;
		static int depth;

		public static void Init()
		{
			depth = -1;
		}

		public static void In()
		{
			++depth;
		}

		public static void In(string msg)
		{
			++depth;
			Msg("> " + msg);
		}

		public static void In(string msg, params object[] args)
		{
			++depth;
			Msg("> " + string.Format(msg, args));
		}

		public static void Out()
		{
			--depth;
		}

		public static void Out(string msg)
		{
			Msg("< " + msg);
			--depth;
		}

		public static void Out(string msg, params object[] args)
		{
			Msg("< " + string.Format(msg,args));
			--depth;
		}

		public static void Msg(string message)
		{
			InnerWrite(message);
		}

		public static void Msg(string message, params object[] args)
		{
			InnerWrite(string.Format(message, args));
		}

		static void InnerWrite(string message)
		{
			if (!active)
				return;
			Debug.Write(DateTime.Now.ToString("yy/MM/dd HH:mm:ss.fff",CultureInfo.InvariantCulture) + string.Format(CultureInfo.InvariantCulture," {0} ",depth));
			for (int i=0; i<depth; i++)
				Debug.Write("  ");
			Debug.WriteLine(message);
		}

	}
}
