using System;
using System.IO;
using System.Runtime.InteropServices;

namespace MiestasDrive;

internal static class Platform
{
	private struct SystemInfo
	{
		public ushort Architecture;

		public ushort Reserved;

		public uint PageSize;

		public IntPtr MinimumAddress;

		public IntPtr MaximumAddress;

		public IntPtr ActiveProcessorMask;

		public uint NumberOfProcessors;

		public uint ProcessorType;

		public uint AllocationGranularity;

		public ushort ProcessorLevel;

		public ushort ProcessorRevision;
	}

	internal static string Architecture
	{
		get
		{
			GetNativeSystemInfo(out var info);
			return info.Architecture switch
			{
				0 => "x86", 
				9 => "x64", 
				12 => "arm64", 
				_ => throw new PlatformNotSupportedException("Ši procesoriaus architektūra nepalaikoma."), 
			};
		}
	}

	[DllImport("kernel32.dll")]
	private static extern void GetNativeSystemInfo(out SystemInfo info);

	internal static bool HasWinFsp()
	{
		string architecture = Architecture;
		string folderPath = Environment.GetFolderPath((architecture == "x86") ? Environment.SpecialFolder.ProgramFiles : Environment.SpecialFolder.ProgramFilesX86);
		return File.Exists(Path.Combine(folderPath, "WinFsp", "bin", "winfsp-" + ((architecture == "arm64") ? "a64" : architecture) + ".dll"));
	}
}

