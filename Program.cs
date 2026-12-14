using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace MiestasDrive;

internal static class Program
{
	[STAThread]
	private static int Main(string[] args)
	{
		if (args.Length == 2 && args[0] == "--onedrive-recycle-bin")
		{
			return OpenOneDriveRecycleBin(args[1]);
		}
		if (args.Length == 1 && args[0] == "--managed-restore")
		{
			try
			{
				return ManagedMode.Restore();
			}
			catch (Exception ex)
			{
				if (!(ex is IOException) && !(ex is Win32Exception) && !(ex is UnauthorizedAccessException))
				{
					throw;
				}
				return 1;
			}
		}
		if (args.Length == 1 && args[0] == "--restore")
		{
			try
			{
				Settings settings = Settings.Read();
				if (!Settings.StartupEnabled())
				{
					return 0;
				}
				Drive.Restore(settings.Letter, settings.Folder);
				return 0;
			}
			catch (Exception ex)
			{
				if (!(ex is IOException) && !(ex is Win32Exception) && !(ex is UnauthorizedAccessException))
				{
					throw;
				}
				return 1;
			}
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		if (args.Length > 0 && args[0] == "--share-file")
		{
			if (args.Length == 2 && UpgradeHandoff.SendFileForSharing(args[1]))
			{
				return 0;
			}
			MessageBox.Show((args.Length != 2) ? "Pasirinkite vieną failą." : "Atverkite „KJJG Drive“ ir pakartokite veiksmą.", "KJJG · Vieša nuoroda");
			return 1;
		}
		if (args.Length == 1 && args[0] == "--local")
		{
			Application.Run(new DriveWindow());
		}
		else
		{
			using Mutex mutex = new Mutex(initiallyOwned: false, "Local\\KJJG-OneDrive-Drive-" + WindowsIdentity.GetCurrent().User.Value);
			string text = ((args.Length == 1) ? args[0] : "");
			bool flag = UpgradeHandoff.Acquire(mutex);
			if (!flag && text != "" && text != "--setup" && text != "--resume-upgrade")
			{
				return 0;
			}
			if (!flag && !UpgradeHandoff.WaitForPreviousVersion(mutex))
			{
				return 0;
			}
			try
			{
				bool updated = !flag || text == "--resume-upgrade" || CloudProfiles.IsScheduledUpgrade(Application.ExecutablePath);
				ExplorerShortcuts.RegisterShareShortcut(Application.ExecutablePath);
				Application.Run(new MultiCloudWindow(text == "--cloud-restore", flag && text == "--setup", updated));
			}
			finally
			{
				mutex.ReleaseMutex();
			}
		}
		return 0;
	}

	private static int OpenOneDriveRecycleBin(string key)
	{
		try
		{
			CloudProfile cloudProfile = CloudProfiles.Load().Find((CloudProfile profile) => profile.Key == key && profile.Provider == "onedrive");
			if (cloudProfile == null)
			{
				MessageBox.Show("Ši „OneDrive“ paskyra neberasta. Pasirinkite ją KJJG skiltyje „Diskai“.", "KJJG Drive");
				return 1;
			}
			string text;
			try
			{
				text = OneDriveRecycleBin.Find(cloudProfile.Directory, null);
			}
			catch (Exception)
			{
				text = null;
			}
			ProcessStartInfo processStartInfo = new ProcessStartInfo(text ?? "https://onedrive.com/");
			processStartInfo.UseShellExecute = true;
			Process.Start(processStartInfo);
			return 0;
		}
		catch (Exception ex2)
		{
			MessageBox.Show("Nepavyko atverti šiukšlinės. " + ex2.Message, "KJJG Drive");
			return 1;
		}
	}

	internal static bool LaunchOneDrive()
	{
		string[] array = new string[3]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
		};
		foreach (string text in array)
		{
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = Path.Combine(text, "Microsoft OneDrive", "OneDrive.exe");
				if (!File.Exists(text2))
				{
					text2 = Path.Combine(text, "Microsoft", "OneDrive", "OneDrive.exe");
				}
				if (File.Exists(text2))
				{
					ProcessStartInfo processStartInfo = new ProcessStartInfo(text2);
					processStartInfo.UseShellExecute = true;
					Process.Start(processStartInfo);
					return true;
				}
			}
		}
		return false;
	}
}

