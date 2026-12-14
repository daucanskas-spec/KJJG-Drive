using System.IO;
using Microsoft.Win32;

namespace MiestasDrive;

internal sealed class Settings
{
	private const string KeyName = "Software\\MiestasOS\\OneDriveDrive";

	private const string RunName = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string RunValue = "MiestasOS.OneDriveDrive";

	internal string Letter;

	internal string Folder;

	internal static Settings Read()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\MiestasOS\\OneDriveDrive");
		Settings settings = new Settings();
		settings.Letter = ((registryKey == null) ? null : (registryKey.GetValue("Letter") as string));
		settings.Folder = ((registryKey == null) ? null : (registryKey.GetValue("Folder") as string));
		return settings;
	}

	internal static bool StartupEnabled()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		return registryKey != null && registryKey.GetValue("MiestasOS.OneDriveDrive") is string;
	}

	internal static void SetStartup(bool enabled, string exe)
	{
		if (!enabled)
		{
			using (RegistryKey startupKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true))
			{
				startupKey?.DeleteValue("MiestasOS.OneDriveDrive", throwOnMissingValue: false);
				return;
			}
		}
		string text = "\"" + exe + "\" --restore";
		if (text.Length > 260)
		{
			throw new IOException("Perkelkite programėlę į aplanką su trumpesniu keliu ir bandykite dar kartą.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		registryKey.SetValue("MiestasOS.OneDriveDrive", text, RegistryValueKind.String);
	}

	internal void Save()
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\MiestasOS\\OneDriveDrive");
		registryKey.SetValue("Letter", Letter, RegistryValueKind.String);
		registryKey.SetValue("Folder", Folder, RegistryValueKind.String);
	}
}

