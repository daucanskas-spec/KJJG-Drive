using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MiestasDrive;

internal sealed class DriveWindow : Form
{
	private readonly ComboBox folder = new ComboBox();

	private readonly ComboBox letter = new ComboBox();

	private readonly Label status = new Label();

	private readonly CheckBox startup = new CheckBox();

	private readonly Label localSpace = new Label();

	private readonly ProgressBar spaceBar = new ProgressBar();

	private readonly Button[] knownButtons = new Button[3];

	private readonly Label[] knownStates = new Label[3];

	private readonly string[] knownPaths = new string[3];

	private readonly Button personal;

	private readonly Environment.SpecialFolder[] knownFolders = new Environment.SpecialFolder[3]
	{
		Environment.SpecialFolder.DesktopDirectory,
		Environment.SpecialFolder.Personal,
		Environment.SpecialFolder.MyPictures
	};

	private readonly ToolTip help = new ToolTip();

	private readonly Button attach;

	private readonly Button disconnect;

	private readonly Button open;

	private readonly Button browse;

	private Settings saved;

	private bool updating;

	internal DriveWindow()
	{
		Text = "KJJG Drive";
		Font = new Font("Segoe UI", 10f);
		BackColor = AppLayout.Canvas;
		ForeColor = AppLayout.Ink;
		base.ClientSize = new Size(694, 625);
		MinimumSize = new Size(480, 400);
		base.StartPosition = FormStartPosition.CenterScreen;
		base.AutoScaleMode = AutoScaleMode.Dpi;
		base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		TableLayoutPanel table = AppLayout.Body(this);
		base.Controls.Add(AppLayout.Header("Mokyklos diskas"));
		AppLayout.Row(table, AppLayout.Text("Sinchronizuojamas aplankas", new Font("Segoe UI", 11f, FontStyle.Bold)));
		TableLayoutPanel tableLayoutPanel = AppLayout.Stack(2);
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		folder.Dock = DockStyle.Fill;
		folder.DropDownStyle = ComboBoxStyle.DropDownList;
		folder.AccessibleName = "Sinchronizuojamas OneDrive aplankas";
		browse = AppLayout.Action("Pasirinkti…", Browse);
		AppLayout.Row(tableLayoutPanel, folder, browse);
		AppLayout.Row(table, tableLayoutPanel);
		TableLayoutPanel tableLayoutPanel2 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel2, AppLayout.Action("OneDrive", StartClient), AppLayout.Action("Rasti aplankus", RefreshFolders));
		AppLayout.Row(table, tableLayoutPanel2);
		TableLayoutPanel tableLayoutPanel3 = AppLayout.Stack(2);
		tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		letter.Dock = DockStyle.Fill;
		letter.MinimumSize = new Size(74, 0);
		letter.DropDownStyle = ComboBoxStyle.DropDownList;
		letter.AccessibleName = "Disko raidė";
		AppLayout.Row(tableLayoutPanel3, AppLayout.Text("Disko raidė"), letter);
		AppLayout.Row(table, tableLayoutPanel3);
		startup.AutoSize = true;
		startup.Dock = DockStyle.Fill;
		startup.Text = "Prijungti įjungus „Windows“";
		CheckBox checkBox = startup;
		EventHandler value = delegate
		{
			if (!updating && Mounted())
			{
				ChangeStartup();
			}
		};
		checkBox.CheckedChanged += value;
		AppLayout.Row(table, startup);
		attach = AppLayout.Action("Prijungti diską", Attach);
		AppLayout.Primary(attach);
		open = AppLayout.Action("Atverti diską", OpenDrive);
		disconnect = AppLayout.Action("Atjungti diską", Detach);
		TableLayoutPanel tableLayoutPanel4 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel4, attach, open);
		AppLayout.Row(tableLayoutPanel4, disconnect, AppLayout.Action("Debesies talpa", OpenCloudStorage));
		AppLayout.Row(table, tableLayoutPanel4);
		AppLayout.ConfigureMessage(status, "Disko būsena");
		AppLayout.Row(table, status);
		AppLayout.Row(table, AppLayout.Text("Vietinio disko vieta", new Font("Segoe UI", 11f, FontStyle.Bold)));
		AppLayout.ConfigureMessage(localSpace, "Laisva vieta vietiniame diske");
		AppLayout.Row(table, localSpace);
		spaceBar.Dock = DockStyle.Fill;
		spaceBar.Height = 10;
		spaceBar.AccessibleName = "Užimta vieta vietiniame diske";
		AppLayout.Row(table, spaceBar);
		AppLayout.Row(table, AppLayout.Text("Aplankai ir duomenys", new Font("Segoe UI", 11f, FontStyle.Bold)));
		TableLayoutPanel tableLayoutPanel5 = AppLayout.Grid(2);
		string[] array = new string[3] { "▣  Darbalaukis", "▤  Dokumentai", "▧  Paveikslėliai" };
		for (int num = 0; num < array.Length; num++)
		{
			int index = num;
			knownButtons[num] = AppLayout.Action(array[num], delegate
			{
				OpenFolder(knownPaths[index]);
			});
			knownStates[num] = AppLayout.Text("");
			AppLayout.Row(tableLayoutPanel5, knownButtons[num], knownStates[num]);
		}
		personal = AppLayout.Action("▰  Mano failai", OpenPersonal);
		help.SetToolTip(personal, "Vieta failams pasirinktame „OneDrive“. Jai taikomos paskyros bendrinimo ir organizacijos taisyklės.");
		Button button = AppLayout.Action("◈  Teams", delegate
		{
			OpenAddress("https://teams.microsoft.com/");
		});
		help.SetToolTip(button, "Pokalbių failai bendrinami su pokalbio dalyviais. Kanalų failai yra „SharePoint“.");
		AppLayout.Row(tableLayoutPanel5, personal, button);
		AppLayout.Row(table, tableLayoutPanel5);
		AppLayout.Row(table, AppLayout.Text("„Mano failai“ yra jūsų „OneDrive“ aplanke."));
		folder.SelectedIndexChanged += delegate
		{
			if (!updating)
			{
				UpdateControls();
			}
		};
		letter.SelectedIndexChanged += delegate
		{
			if (!updating)
			{
				UpdateControls();
			}
		};
		saved = Settings.Read();
		updating = true;
		startup.Checked = !Drive.ValidLetter(saved.Letter) || Settings.StartupEnabled();
		updating = false;
		RefreshFolders();
		Timer meterRefresh = new Timer
		{
			Interval = 20000
		};
		meterRefresh.Tick += delegate
		{
			UpdateSpace();
		};
		meterRefresh.Start();
		base.FormClosed += delegate
		{
			meterRefresh.Dispose();
			help.Dispose();
		};
	}

	private bool Mounted()
	{
		return saved != null && Drive.MapsTo(saved.Letter, saved.Folder);
	}

	private void UpdateControls()
	{
		bool flag = Mounted();
		attach.Enabled = !flag && folder.SelectedIndex >= 0 && letter.SelectedIndex >= 0;
		Button button = open;
		bool enabled = (disconnect.Enabled = flag);
		button.Enabled = enabled;
		ComboBox comboBox = folder;
		ComboBox comboBox2 = letter;
		enabled = (browse.Enabled = !flag);
		enabled = (comboBox2.Enabled = enabled);
		comboBox.Enabled = enabled;
		UpdateShortcuts();
		UpdateSpace();
	}

	private void UpdateSpace()
	{
		if (!(folder.SelectedItem is string text))
		{
			localSpace.Text = "Pasirinkite „OneDrive“ aplanką.";
			spaceBar.Value = 0;
			return;
		}
		try
		{
			localSpace.Text = FolderStatus.LocalCapacity(text, out var usedPercent);
			spaceBar.Value = usedPercent;
		}
		catch (Exception ex)
		{
			if (!(ex is IOException) && !(ex is UnauthorizedAccessException))
			{
				throw;
			}
			localSpace.Text = "Vietinio disko talpa nepasiekiama.";
			spaceBar.Value = 0;
		}
	}

	private void UpdateShortcuts()
	{
		string selected = folder.SelectedItem as string;
		List<string> list = OneDriveFolders.Detect();
		bool flag = selected != null && list.Exists((string text) => string.Equals(text, selected, StringComparison.OrdinalIgnoreCase) || FolderStatus.IsInside(selected, text));
		for (int num = 0; num < knownFolders.Length; num++)
		{
			string path = Environment.GetFolderPath(knownFolders[num]);
			knownPaths[num] = path;
			bool flag2 = Directory.Exists(path);
			knownButtons[num].Enabled = flag2;
			knownStates[num].Text = ((!flag2) ? "Aplankas nepasiekiamas" : ((flag && FolderStatus.IsInside(path, selected)) ? "Pasirinktame „OneDrive“" : (list.Exists((string root) => FolderStatus.IsInside(path, root)) ? "Kitame „OneDrive“ aplanke" : "Šiame kompiuteryje")));
			help.SetToolTip(knownButtons[num], knownStates[num].Text);
		}
		personal.Enabled = flag;
		personal.Text = "▰  Mano failai";
	}

	private void OpenPersonal()
	{
		try
		{
			if (personal.Enabled)
			{
				string path = Drive.Normalize(folder.SelectedItem as string);
				string path2 = Path.Combine(path, "Mano failai");
				Directory.CreateDirectory(path2);
				UpdateShortcuts();
				OpenFolder(path2);
			}
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void OpenFolder(string path)
	{
		try
		{
			if (Directory.Exists(path))
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo(path);
				processStartInfo.UseShellExecute = true;
				Process.Start(processStartInfo);
			}
			else
			{
				Report("Aplankas dabar nepasiekiamas.", error: true);
			}
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void OpenAddress(string url)
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(url);
			processStartInfo.UseShellExecute = true;
			Process.Start(processStartInfo);
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void OpenCloudStorage()
	{
		OpenAddress("https://onedrive.cloud.microsoft/");
	}

	private void RefreshFolders()
	{
		try
		{
			updating = true;
			string text = (Mounted() ? saved.Folder : ((folder.SelectedItem as string) ?? saved.Folder));
			folder.Items.Clear();
			List<string> list = OneDriveFolders.Detect();
			foreach (string item in list)
			{
				folder.Items.Add(item);
			}
			if (text != null && Directory.Exists(text) && !folder.Items.Contains(text))
			{
				folder.Items.Add(text);
			}
			folder.SelectedItem = text;
			if (folder.SelectedIndex < 0 && folder.Items.Count > 0)
			{
				folder.SelectedItem = list.Find(IsSchoolFolder) ?? folder.Items[0];
			}
			RefreshLetters();
			if (Mounted())
			{
				Report("Prijungtas " + saved.Letter + " diskas. Jį rasite skiltyje „Šis kompiuteris“.");
			}
			else if (folder.Items.Count == 0)
			{
				Report("Paleiskite „OneDrive“ ir prisijunkite. Tada spauskite „Rasti aplankus“.");
			}
			else
			{
				Report("Pasirinkite aplanką bei laisvą disko raidę ir prijunkite diską.");
			}
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
		finally
		{
			updating = false;
			UpdateControls();
		}
	}

	private static bool IsSchoolFolder(string path)
	{
		string fileName = Path.GetFileName(path);
		return fileName.IndexOf("Jablonsk", StringComparison.OrdinalIgnoreCase) >= 0 || fileName.IndexOf("KJJG", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private void RefreshLetters()
	{
		string text = letter.SelectedItem as string;
		letter.Items.Clear();
		foreach (string item in Drive.Letters())
		{
			letter.Items.Add(item);
		}
		if (Mounted())
		{
			letter.Items.Add(saved.Letter);
		}
		string[] array = new string[3] { saved.Letter, text, "O:" };
		foreach (string text2 in array)
		{
			if (text2 != null && letter.Items.Contains(text2))
			{
				letter.SelectedItem = text2;
				return;
			}
		}
		if (letter.Items.Count > 0)
		{
			letter.SelectedIndex = 0;
		}
	}

	private void Report(string message, bool error = false)
	{
		status.ForeColor = (error ? Color.FromArgb(147, 38, 44) : AppLayout.Wine);
		status.Text = message;
	}

	private void StartClient()
	{
		try
		{
			if (Program.LaunchOneDrive())
			{
				Report("Prisijunkite „OneDrive“ lange. Tada spauskite „Rasti aplankus“.");
				return;
			}
			Report("Atveriamas oficialus „OneDrive“ atsisiuntimo puslapis.");
			ProcessStartInfo processStartInfo = new ProcessStartInfo("https://support.microsoft.com/onedrive/download-onedrive");
			processStartInfo.UseShellExecute = true;
			Process.Start(processStartInfo);
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void Browse()
	{
		FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "Pasirinkite originalų „OneDrive“ aplanką";
		folderBrowserDialog.ShowNewFolderButton = false;
		folderBrowserDialog.SelectedPath = (folder.SelectedItem as string) ?? "";
		using FolderBrowserDialog folderBrowserDialog2 = folderBrowserDialog;
		if (folderBrowserDialog2.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		try
		{
			string text = Drive.Normalize(folderBrowserDialog2.SelectedPath);
			if (!folder.Items.Contains(text))
			{
				folder.Items.Add(text);
			}
			folder.SelectedItem = text;
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void Attach()
	{
		try
		{
			Settings settings = new Settings();
			settings.Letter = letter.SelectedItem as string;
			settings.Folder = Drive.Normalize(folder.SelectedItem as string);
			Settings settings2 = settings;
			Drive.Attach(settings2.Letter, settings2.Folder);
			try
			{
				settings2.Save();
			}
			catch
			{
				Drive.Detach(settings2.Letter, settings2.Folder);
				throw;
			}
			saved = settings2;
			RefreshFolders();
			ChangeStartup();
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void ChangeStartup()
	{
		try
		{
			Settings.SetStartup(startup.Checked, Application.ExecutablePath);
		}
		catch (Exception ex)
		{
			updating = true;
			startup.Checked = Settings.StartupEnabled();
			updating = false;
			Report("Diskas prijungtas. Automatinio atkūrimo pakeisti nepavyko. " + ex.Message, error: true);
		}
	}

	private void OpenDrive()
	{
		try
		{
			if (Mounted())
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo("explorer.exe", saved.Letter + "\\");
				processStartInfo.UseShellExecute = true;
				Process.Start(processStartInfo);
			}
			else
			{
				RefreshFolders();
			}
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void Detach()
	{
		try
		{
			Settings.SetStartup(enabled: false, Application.ExecutablePath);
			Drive.Detach(saved.Letter, saved.Folder);
			startup.Checked = false;
			RefreshFolders();
			Report("Diskas atjungtas. „OneDrive“ failai tebėra savo aplanke.");
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}
}

