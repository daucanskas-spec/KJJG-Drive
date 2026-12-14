using System;
using System.IO;
using System.Linq;

namespace MiestasDrive;

internal static class FileCopies
{
	internal static string Destination(string profileKey)
	{
		return "KJJG sinchronizacija/" + Environment.MachineName + "-" + Guid.ParseExact(profileKey, "N").ToString("N").Substring(0, 8);
	}

	internal static string LocalSource(string source, bool folder)
	{
		string path = Path.GetFullPath(source).TrimEnd('\\', '/');
		string pathRoot = Path.GetPathRoot(source);
		if (pathRoot == null || pathRoot.Length != 3 || pathRoot[1] != ':' || path.Length < 4 || new DriveInfo(pathRoot).DriveType != DriveType.Fixed)
		{
			throw new IOException("Rinkitės failą arba aplanką vietiniame kompiuterio diske.");
		}
		string text = Drive.Target(pathRoot.Substring(0, 2).ToUpperInvariant());
		if (text == null || !text.StartsWith("\\Device\\HarddiskVolume", StringComparison.OrdinalIgnoreCase) || OneDriveFolders.Detect().Any((string cloud) => string.Equals(path, cloud, StringComparison.OrdinalIgnoreCase) || FolderStatus.IsInside(path, cloud)))
		{
			throw new IOException("Pasirinkite aplanką, kurio dar netvarko kita sinchronizavimo programa.");
		}
		if ((!folder && !File.Exists(path)) || (folder && !Directory.Exists(path)))
		{
			throw new IOException("Pasirinkto failo arba aplanko nepavyko rasti.");
		}
		string text2 = path;
		while (text2.Length > 3)
		{
			if ((File.GetAttributes(text2) & FileAttributes.ReparsePoint) != 0)
			{
				throw new IOException("Pasirinkite vietinį failą arba aplanką be nuorodų.");
			}
			text2 = Path.GetDirectoryName(text2);
		}
		return path;
	}

	internal static void Copy(CloudMount engine, string profileKey, FileCopyRule rule)
	{
		string text = LocalSource(rule.Source, rule.Folder);
		string fileName = Path.GetFileName(text);
		string text2 = Guid.ParseExact(rule.Key, "N").ToString("N").Substring(0, 8);
		string text3 = "KJJG:" + Destination(profileKey) + "/";
		string dstFs = text3 + (rule.Folder ? (fileName + " (" + text2 + ")") : ("Failai (" + text2 + ")"));
		var config = new
		{
			UpdateOlder = true,
			BackupDir = text3 + "Ankstesnės versijos/" + text2,
			Suffix = "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"),
			SuffixKeepExtension = true
		};
		if (rule.Folder)
		{
			engine.Request("sync/copy", new
			{
				srcFs = text,
				dstFs = dstFs,
				_config = config
			}, 28800000);
		}
		else
		{
			engine.Request("operations/copyfile", new
			{
				srcFs = Path.GetDirectoryName(text),
				srcRemote = fileName,
				dstFs = dstFs,
				dstRemote = fileName,
				_config = config
			}, 28800000);
		}
	}
}

