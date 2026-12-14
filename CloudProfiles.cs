using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace MiestasDrive;

internal static class CloudProfiles
{
	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string RunValue = "MiestasOS.KJJGCloudDrive";

	private const string Preferences = "Software\\KJJG\\DebesiesDiskai";

	private static readonly string FileName = Path.Combine(CloudMount.Data, "paskyros.json");

	internal static void ScheduleUpgrade(string executable)
	{
		string text = ResumeCommand(executable);
		if (text.Length > 260)
		{
			throw new IOException("Atnaujinimui po perkrovimo reikia trumpesnio programėlės aplanko kelio.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		registryKey.SetValue("MiestasOS.KJJGCloudDrive", text, RegistryValueKind.String);
	}

	internal static bool IsScheduledUpgrade(string executable)
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		return registryKey != null && string.Equals(registryKey.GetValue("MiestasOS.KJJGCloudDrive") as string, ResumeCommand(executable), StringComparison.OrdinalIgnoreCase);
	}

	private static string ResumeCommand(string executable)
	{
		return "\"" + executable + "\" --resume-upgrade";
	}

	internal static bool? LaunchAtLogon()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\KJJG\\DebesiesDiskai");
		object obj = registryKey?.GetValue("LaunchAtLogon");
		return (obj is int) ? new bool?((int)obj != 0) : ((bool?)null);
	}

	internal static List<CloudProfile> Load()
	{
		if (!File.Exists(FileName))
		{
			return new List<CloudProfile>();
		}
		List<CloudProfile> list = new JavaScriptSerializer().Deserialize<List<CloudProfile>>(File.ReadAllText(FileName));
		if (list == null)
		{
			return new List<CloudProfile>();
		}
		list.RemoveAll((CloudProfile account) => account == null || !Guid.TryParseExact(account.Key, "N", out var _) || (account.Provider != "onedrive" && account.Provider != "drive") || string.IsNullOrWhiteSpace(account.Name));
		foreach (CloudProfile item in list)
		{
			if (item.CopyRules == null)
			{
				item.CopyRules = new List<FileCopyRule>();
			}
			if (!(item.Provider != "onedrive"))
			{
				try
				{
					item.OneDriveIdentity = OneDriveIdentityFromConfig(item.Directory);
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}
		MarkDuplicateOneDrives(list);
		return list;
	}

	internal static void MarkDuplicateOneDrives(IEnumerable<CloudProfile> profiles)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (CloudProfile profile in profiles)
		{
			profile.IsDuplicate = profile.Provider == "onedrive" && profile.OneDriveIdentity != null && !hashSet.Add(profile.OneDriveIdentity);
		}
	}

	internal static string OneDriveIdentityFromConfig(string directory)
	{
		Dictionary<string, string> dictionary = ReadRemoteConfig(Path.Combine(directory, "onedrive.conf"), "type", "drive_id", "region");
		if (!dictionary.TryGetValue("type", out var value) || value != "onedrive" || !dictionary.TryGetValue("drive_id", out var value2) || string.IsNullOrWhiteSpace(value2))
		{
			return null;
		}
		if (Regex.IsMatch(value2, "\\A[0-9a-fA-F]{16}\\z"))
		{
			value2 = value2.ToUpperInvariant();
		}
		string value3;
		return ((dictionary.TryGetValue("region", out value3) && value3.Length > 0) ? value3.ToLowerInvariant() : "global") + ":" + value2;
	}

	internal static Dictionary<string, string> ReadRemoteConfig(string path, params string[] keys)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(path))
		{
			return dictionary;
		}
		HashSet<string> hashSet = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
		bool flag = false;
		foreach (string item in File.ReadLines(path))
		{
			string text = item.Trim();
			if (text.StartsWith("[", StringComparison.Ordinal))
			{
				if (flag)
				{
					break;
				}
				flag = text == "[KJJG]";
			}
			else
			{
				if (!flag)
				{
					continue;
				}
				int num = text.IndexOf('=');
				if (num > 0)
				{
					string text2 = text.Substring(0, num).Trim();
					if (hashSet.Count == 0 || hashSet.Contains(text2))
					{
						dictionary[text2] = text.Substring(num + 1).Trim();
					}
				}
			}
		}
		return dictionary;
	}

	internal static void Save(List<CloudProfile> profiles, string executable, bool? launchAtLogon = null)
	{
		CloudMount.PrepareStorage();
		bool flag = (launchAtLogon ?? LaunchAtLogon()) ?? profiles.Exists((CloudProfile account) => !account.IsDuplicate && (account.HasAutomaticCopies || (account.RestoreAtLogon && Drive.ValidLetter(account.Letter))));
		string text = "\"" + executable + "\" --cloud-restore";
		if (flag && text.Length > 260)
		{
			throw new IOException("Automatiniam atkūrimui pasirinkite trumpesnį programėlės aplanko kelią.");
		}
		string text2 = FileName + ".tmp";
		File.WriteAllText(text2, new JavaScriptSerializer().Serialize(profiles), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (File.Exists(FileName))
		{
			File.Replace(text2, FileName, null);
		}
		else
		{
			File.Move(text2, FileName);
		}
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
		{
			if (flag)
			{
				registryKey.SetValue("MiestasOS.KJJGCloudDrive", text);
			}
			else
			{
				registryKey.DeleteValue("MiestasOS.KJJGCloudDrive", throwOnMissingValue: false);
			}
		}
		if (launchAtLogon.HasValue)
		{
			using (RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\KJJG\\DebesiesDiskai"))
			{
				registryKey2.SetValue("LaunchAtLogon", launchAtLogon.Value ? 1 : 0, RegistryValueKind.DWord);
			}
		}
	}
}

