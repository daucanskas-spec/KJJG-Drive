using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace MiestasDrive;

internal static class ManagedMode
{
	private const string Policy = "SOFTWARE\\KJJG\\OneDriveDiskas";

	internal static int Restore()
	{
		string expectedTenant;
		string letter;
		using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\KJJG\\OneDriveDiskas"))
		{
			if (registryKey == null)
			{
				return 0;
			}
			expectedTenant = registryKey.GetValue("TenantId") as string;
			letter = (registryKey.GetValue("DriveLetter") as string) ?? "O:";
		}
		if (!Drive.ValidLetter(letter) || Drive.Target(letter) != null)
		{
			return 0;
		}
		for (int i = 0; i < 36; i++)
		{
			string text = WorkFolder(expectedTenant);
			if (text != null)
			{
				if (Drive.Target(letter) == null)
				{
					Drive.Attach(letter, text);
				}
				return 0;
			}
			Thread.Sleep(2500);
		}
		return 0;
	}

	internal static string WorkFolder(string expectedTenant)
	{
		List<string> list = new List<string>();
		using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\OneDrive\\Accounts"))
		{
			if (registryKey == null)
			{
				return null;
			}
			string[] subKeyNames = registryKey.GetSubKeyNames();
			foreach (string text in subKeyNames)
			{
				if (!text.StartsWith("Business", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				using RegistryKey registryKey2 = registryKey.OpenSubKey(text);
				if (registryKey2 == null)
				{
					continue;
				}
				string b = (registryKey2.GetValue("ConfiguredTenantId") as string) ?? (registryKey2.GetValue("TenantId") as string);
				if (string.IsNullOrEmpty(expectedTenant) || string.Equals(expectedTenant, b, StringComparison.OrdinalIgnoreCase))
				{
					string text2 = registryKey2.GetValue("UserFolder") as string;
					if (Directory.Exists(text2))
					{
						list.Add(Drive.Normalize(text2));
					}
				}
			}
		}
		return (list.Count == 1) ? list[0] : null;
	}
}

