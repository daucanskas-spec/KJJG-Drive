using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MiestasDrive;

internal static class Drive
{
	private const uint RawTargetPath = 1u;

	private const uint RemoveDefinition = 2u;

	private const uint ExactMatch = 4u;

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern uint QueryDosDevice(string device, StringBuilder target, int length);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool DefineDosDevice(uint flags, string device, string target);

	internal static bool ValidLetter(string letter)
	{
		return letter != null && letter.Length == 2 && letter[0] >= 'D' && letter[0] <= 'Z' && letter[1] == ':';
	}

	internal static string Normalize(string folder)
	{
		if (string.IsNullOrWhiteSpace(folder) || folder.Length < 4 || folder[1] != ':' || folder[2] != '\\')
		{
			throw new IOException("Pasirinkite vietinį „OneDrive“ aplanką.");
		}
		string text = Path.GetFullPath(folder.Trim()).TrimEnd('\\', '/');
		if (text.Length <= 2 || !Directory.Exists(text))
		{
			throw new IOException("Pasirinkto aplanko nepavyko rasti.");
		}
		string pathRoot = Path.GetPathRoot(text);
		DriveType driveType = new DriveInfo(pathRoot).DriveType;
		if (driveType != DriveType.Fixed && driveType != DriveType.Removable)
		{
			throw new IOException("„OneDrive“ aplankas turi būti vietiniame arba USB diske.");
		}
		string text2 = Target(pathRoot.Substring(0, 2).ToUpperInvariant());
		if (text2 != null && text2.StartsWith("\\??\\", StringComparison.Ordinal))
		{
			throw new IOException("Pasirinkite originalų „OneDrive“ aplanką jo vietiniame diske.");
		}
		return text;
	}

	internal static string Target(string letter)
	{
		StringBuilder stringBuilder = new StringBuilder(32768);
		if (QueryDosDevice(letter, stringBuilder, stringBuilder.Capacity) != 0)
		{
			return stringBuilder.ToString();
		}
		int lastWin32Error = Marshal.GetLastWin32Error();
		if (lastWin32Error == 2 || lastWin32Error == 3)
		{
			return null;
		}
		throw new Win32Exception(lastWin32Error);
	}

	internal static bool MapsTo(string letter, string folder)
	{
		return ValidLetter(letter) && !string.IsNullOrEmpty(folder) && string.Equals(Target(letter), "\\??\\" + folder, StringComparison.OrdinalIgnoreCase);
	}

	internal static void Attach(string letter, string folder)
	{
		if (!ValidLetter(letter))
		{
			throw new IOException("Pasirinkite disko raidę nuo D: iki Z:.");
		}
		folder = Normalize(folder);
		if (Target(letter) != null)
		{
			throw new IOException("Pasirinkta disko raidė užimta.");
		}
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "subst.exe"), letter + " \"" + folder + "\"");
		processStartInfo.UseShellExecute = false;
		processStartInfo.CreateNoWindow = true;
		processStartInfo.RedirectStandardOutput = true;
		processStartInfo.RedirectStandardError = true;
		ProcessStartInfo startInfo = processStartInfo;
		using Process process = Process.Start(startInfo);
		process.WaitForExit();
		if (process.ExitCode != 0 || !MapsTo(letter, folder))
		{
			throw new IOException("„Windows“ nepavyko prijungti disko. Pabandykite kitą raidę.");
		}
	}

	internal static void Detach(string letter, string folder)
	{
		if (!MapsTo(letter, folder))
		{
			throw new IOException("Disko raidė šiuo metu nepriskirta šiai programėlei.");
		}
		string target = "\\??\\" + folder;
		if (!DefineDosDevice(7u, letter, target))
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "„Windows“ nepavyko atjungti disko.");
		}
	}

	internal static void Restore(string letter, string folder)
	{
		if (ValidLetter(letter) && Directory.Exists(folder) && Target(letter) == null)
		{
			Attach(letter, folder);
		}
	}

	internal static List<string> Letters()
	{
		List<string> list = new List<string>();
		for (char c = 'D'; c <= 'Z'; c = (char)(c + 1))
		{
			string text = c + ":";
			if (Target(text) == null)
			{
				list.Add(text);
			}
		}
		return list;
	}
}

