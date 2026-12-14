using System;
using System.Globalization;
using System.IO;

namespace MiestasDrive;

internal static class FolderStatus
{
	internal const string PersonalFolder = "Mano failai";

	internal static bool IsInside(string folder, string root)
	{
		if (string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(root))
		{
			return false;
		}
		string text = Path.GetFullPath(folder).TrimEnd('\\', '/');
		string text2 = Path.GetFullPath(root).TrimEnd('\\', '/');
		return text.StartsWith(text2 + "\\", StringComparison.OrdinalIgnoreCase);
	}

	internal static string LocalCapacity(string folder, out int usedPercent)
	{
		DriveInfo driveInfo = new DriveInfo(Path.GetPathRoot(folder));
		long totalSize = driveInfo.TotalSize;
		long availableFreeSpace = driveInfo.AvailableFreeSpace;
		usedPercent = ((totalSize > 0) ? ((int)Math.Round(100.0 - 100.0 * (double)availableFreeSpace / (double)totalSize)) : 0);
		usedPercent = Math.Max(0, Math.Min(100, usedPercent));
		return "Laisva " + Bytes(availableFreeSpace) + " iš " + Bytes(totalSize) + " · " + driveInfo.Name.Substring(0, 2);
	}

	private static string Bytes(long bytes)
	{
		string[] array = new string[5] { "B", "KB", "MB", "GB", "TB" };
		double num = bytes;
		int num2 = 0;
		while (num >= 1024.0 && num2 < array.Length - 1)
		{
			num /= 1024.0;
			num2++;
		}
		return num.ToString("0.##", CultureInfo.GetCultureInfo("lt-LT")) + " " + array[num2];
	}
}

