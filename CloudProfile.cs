using System;
using System.Collections.Generic;
using System.IO;

namespace MiestasDrive;

public sealed class CloudProfile
{
	public string Key { get; set; }

	public string Provider { get; set; }

	public string Name { get; set; }

	public string Letter { get; set; }

	public bool RestoreAtLogon { get; set; }

	public bool CopyEnabled { get; set; }

	public List<FileCopyRule> CopyRules { get; set; }

	public Dictionary<string, string> FolderIcons { get; set; }

	internal bool HasAutomaticCopies => !IsDuplicate && CopyEnabled && CopyRules != null && CopyRules.Count > 0;

	internal string OneDriveIdentity { get; set; }

	internal bool IsDuplicate { get; set; }

	internal string Directory => Path.Combine(CloudMount.Data, "accounts", Guid.ParseExact(Key, "N").ToString("N"));

	public CloudProfile()
	{
		CopyRules = new List<FileCopyRule>();
	}

	public override string ToString()
	{
		return Name;
	}
}

