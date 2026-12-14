using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Win32;

namespace MiestasDrive;

internal static class OneDriveFolders
{
	internal static List<string> Detect()
	{
		List<string> list = new List<string>();
		string[] subKeyNames;
		using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\OneDrive\\Accounts"))
		{
			if (registryKey != null)
			{
				subKeyNames = registryKey.GetSubKeyNames();
				foreach (string name in subKeyNames)
				{
					using RegistryKey registryKey2 = registryKey.OpenSubKey(name);
					if (registryKey2 != null)
					{
						Add(list, registryKey2.GetValue("UserFolder") as string);
					}
				}
			}
		}
		subKeyNames = new string[3] { "OneDrive", "OneDriveCommercial", "OneDriveConsumer" };
		foreach (string name in subKeyNames)
		{
			Add(list, Environment.GetEnvironmentVariable(name));
		}
		return list;
	}

	private static void Add(List<string> folders, string folder)
	{
		if (string.IsNullOrWhiteSpace(folder))
		{
			return;
		}
		try
		{
			string path = Drive.Normalize(folder);
			if (!folders.Exists((string existing) => string.Equals(existing, path, StringComparison.OrdinalIgnoreCase)))
			{
				folders.Add(path);
			}
		}
		catch (IOException)
		{
		}
		catch (ArgumentException)
		{
		}
		catch (Win32Exception)
		{
		}
	}
}

