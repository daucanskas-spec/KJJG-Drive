using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MiestasDrive;

internal static class UpgradeHandoff
{
	private struct CopyData
	{
		internal IntPtr Kind;

		internal int ByteCount;

		internal IntPtr Data;
	}

	private delegate bool EnumerateWindow(IntPtr window, IntPtr context);

	private const string Caption = "KJJG Drive";

	private const int ShowWithoutFocus = 4;

	private const uint GetText = 13u;

	private const uint ButtonClicked = 245u;

	internal const int CopyDataMessage = 74;

	private const int ShareFileCode = 1263162184;

	internal static readonly uint UpdateMessage = RegisterWindowMessage("KJJG.DebesiesDiskai.SafeUpgrade");

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern uint RegisterWindowMessage(string name);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumerateWindow callback, IntPtr context);

	[DllImport("user32.dll")]
	private static extern bool EnumChildWindows(IntPtr parent, EnumerateWindow callback, IntPtr context);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetWindowText(IntPtr window, StringBuilder text, int length);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr window);

	[DllImport("user32.dll")]
	private static extern bool IsWindowEnabled(IntPtr window);

	[DllImport("user32.dll")]
	private static extern bool ShowWindowAsync(IntPtr window, int command);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr window);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageTimeoutW")]
	private static extern IntPtr Dispatch(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageTimeoutW")]
	private static extern IntPtr ReadText(IntPtr window, uint message, IntPtr size, StringBuilder buffer, uint flags, uint timeout, out IntPtr result);

	internal static bool Acquire(Mutex mutex)
	{
		try
		{
			return mutex.WaitOne(0);
		}
		catch (AbandonedMutexException)
		{
			return true;
		}
	}

	private static IntPtr FindMainWindow(out Version version)
	{
		IntPtr match = IntPtr.Zero;
		Version found = null;
		int currentPID;
		using (Process process = Process.GetCurrentProcess())
		{
			currentPID = process.Id;
		}
		EnumWindows(delegate(IntPtr window, IntPtr context)
		{
			StringBuilder stringBuilder = new StringBuilder(160);
			GetWindowText(window, stringBuilder, stringBuilder.Capacity);
			if (stringBuilder.ToString() != "KJJG Drive" && stringBuilder.ToString() != "KJJG debesies diskai")
			{
				return true;
			}
			GetWindowThreadProcessId(window, out var pid);
			if (pid != (uint)currentPID)
			{
				try
				{
					using Process process2 = Process.GetProcessById((int)pid);
					FileVersionInfo fileVersionInfo = process2.MainModule.FileVersionInfo;
					if (fileVersionInfo.ProductName != "KJJG Drive" && fileVersionInfo.ProductName != "KJJG OneDrive diskas")
					{
						return true;
					}
					found = new Version(fileVersionInfo.FileMajorPart, fileVersionInfo.FileMinorPart, fileVersionInfo.FileBuildPart, fileVersionInfo.FilePrivatePart);
					match = window;
					return false;
				}
				catch (ArgumentException)
				{
					return true;
				}
				catch (InvalidOperationException)
				{
					return true;
				}
				catch (Win32Exception)
				{
					return true;
				}
			}
			return true;
		}, IntPtr.Zero);
		version = found;
		return match;
	}

	internal static bool SendFileForSharing(string path)
	{
		Version version;
		IntPtr intPtr = FindMainWindow(out version);
		if (intPtr == IntPtr.Zero || string.IsNullOrEmpty(path) || path.Length > 32766)
		{
			return false;
		}
		CopyData structure = new CopyData
		{
			Kind = (IntPtr)1263162184,
			ByteCount = (path.Length + 1) * 2,
			Data = Marshal.StringToHGlobalUni(path)
		};
		IntPtr intPtr2 = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(CopyData)));
		try
		{
			Marshal.StructureToPtr(structure, intPtr2, fDeleteOld: false);
			IntPtr result;
			return Dispatch(intPtr, 74u, IntPtr.Zero, intPtr2, 2u, 2000u, out result) != IntPtr.Zero && result == (IntPtr)1;
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr2);
			Marshal.FreeHGlobal(structure.Data);
		}
	}

	internal static string ReadSharedFile(IntPtr buffer)
	{
		if (buffer == IntPtr.Zero)
		{
			return null;
		}
		CopyData copyData = (CopyData)Marshal.PtrToStructure(buffer, typeof(CopyData));
		if (copyData.Kind != (IntPtr)1263162184 || copyData.Data == IntPtr.Zero || copyData.ByteCount < 4 || copyData.ByteCount > 65534 || copyData.ByteCount % 2 != 0)
		{
			return null;
		}
		int num = copyData.ByteCount / 2 - 1;
		if (Marshal.ReadInt16(copyData.Data, num * 2) != 0)
		{
			return null;
		}
		string text = Marshal.PtrToStringUni(copyData.Data, num);
		return (text.IndexOf('\0') >= 0) ? null : text;
	}

	private static IntPtr FindButton(IntPtr main, string text)
	{
		IntPtr match = IntPtr.Zero;
		EnumChildWindows(main, delegate(IntPtr child, IntPtr context)
		{
			if (!IsWindowVisible(child) || !IsWindowEnabled(child))
			{
				return true;
			}
			StringBuilder stringBuilder = new StringBuilder(140);
			ReadText(child, 13u, (IntPtr)stringBuilder.Capacity, stringBuilder, 2u, 200u, out var _);
			if (stringBuilder.ToString() != text)
			{
				return true;
			}
			match = child;
			return false;
		}, IntPtr.Zero);
		return match;
	}

	private static bool Click(IntPtr button)
	{
		if (button == IntPtr.Zero)
		{
			return false;
		}
		IntPtr result;
		return Dispatch(button, 245u, IntPtr.Zero, IntPtr.Zero, 2u, 1000u, out result) != IntPtr.Zero;
	}

	internal static async Task<bool> RequestLegacyExit(IntPtr window)
	{
		if (!IsWindowVisible(window))
		{
			ShowWindowAsync(window, 4);
			await Task.Delay(150);
		}
		IntPtr exit = FindButton(window, "Išjungti programą");
		if (exit != IntPtr.Zero)
		{
			return Click(exit);
		}
		if (Click(FindButton(window, "Nustatymai")))
		{
			await Task.Delay(100);
		}
		if (Click(FindButton(window, "Programa")))
		{
			await Task.Delay(100);
		}
		return Click(FindButton(window, "Išjungti programą"));
	}

	internal static bool WaitForPreviousVersion(Mutex instance)
	{
		Version target = Assembly.GetExecutingAssembly().GetName().Version;
		Version older;
		IntPtr existing = FindMainWindow(out older);
		if (older != null && older >= target)
		{
			ShowWindowAsync(existing, 4);
			SetForegroundWindow(existing);
			return false;
		}
		Form progress = new Form
		{
			Text = "KJJG atnaujinimas",
			StartPosition = FormStartPosition.CenterScreen,
			ClientSize = new Size(520, 265),
			MinimumSize = new Size(450, 245),
			AutoScaleMode = AutoScaleMode.Dpi,
			Font = new Font("Segoe UI", 10f),
			FormBorderStyle = FormBorderStyle.Sizable,
			MaximizeBox = false,
			MinimizeBox = false
		};
		try
		{
			TableLayoutPanel tableLayoutPanel = AppLayout.Body(progress);
			tableLayoutPanel.Padding = new Padding(18, 12, 18, 12);
			Label message = AppLayout.Text("Laukiama, kol ankstesnė versija saugiai užsidarys.");
			AppLayout.Row(tableLayoutPanel, AppLayout.Text("Diegiama nauja KJJG versija", new Font("Segoe UI", 13f, FontStyle.Bold), AppLayout.DeepWine));
			AppLayout.Row(tableLayoutPanel, message);
			Button defer = AppLayout.Action("Paruošti paleidimą po perkrovimo", delegate
			{
				try
				{
					CloudProfiles.ScheduleUpgrade(Application.ExecutablePath);
					MessageBox.Show(progress, "Atnaujinimas paruoštas. Išsaugokite atvertus failus ir perkraukite kompiuterį, kai galėsite. Prisijungus paleisime naują KJJG versiją.", "KJJG Drive");
					progress.Close();
				}
				catch (Exception ex)
				{
					message.Text = ex.Message;
				}
			});
			defer.Visible = false;
			AppLayout.Primary(defer);
			AppLayout.Row(tableLayoutPanel, defer);
			Button button = AppLayout.Action("Nutraukti laukimą", delegate
			{
				progress.Close();
			});
			AppLayout.Row(tableLayoutPanel, button);
			progress.CancelButton = button;
			bool acquired = false;
			bool requested = false;
			Stopwatch started = Stopwatch.StartNew();
			TimeSpan retryLegacyAt = TimeSpan.Zero;
			progress.Shown += async delegate
			{
				while (!progress.IsDisposed && progress.Visible)
				{
					if (Acquire(instance))
					{
						acquired = true;
						progress.Close();
						break;
					}
					try
					{
						existing = FindMainWindow(out older);
						if (older != null && older >= target)
						{
							ShowWindowAsync(existing, 4);
							SetForegroundWindow(existing);
							progress.Close();
							break;
						}
						bool affected = older != null && older < new Version(1, 3, 1);
						if (older != null && older >= new Version(1, 2, 4) && (!affected || !requested))
						{
							requested |= Dispatch(existing, UpdateMessage, IntPtr.Zero, IntPtr.Zero, 2u, 1000u, out var result) != IntPtr.Zero && result != IntPtr.Zero;
						}
						else if (older != null && older >= new Version(1, 2, 2) && started.Elapsed >= retryLegacyAt)
						{
							requested |= await RequestLegacyExit(existing);
							retryLegacyAt = started.Elapsed.Add(TimeSpan.FromSeconds(8.0));
						}
						if (!progress.IsDisposed && started.Elapsed.TotalSeconds > 4.0)
						{
							defer.Visible = true;
							message.Text = ((affected && requested) ? "Ankstesnė versija gali klaidingai laikyti diską užimtu. Galite paruošti naujos versijos paleidimą po perkrovimo." : "Laukiama, kol bus užverti disko failai ir baigsis įkėlimas. Prireikus galite atnaujinimą užbaigti po perkrovimo.");
						}
					}
					catch (Exception ex)
					{
						if (!progress.IsDisposed)
						{
							message.Text = "Laukiama ankstesnės KJJG versijos. " + ex.Message;
						}
					}
					await Task.Delay(1000);
				}
			};
			progress.ShowDialog();
			return acquired;
		}
		finally
		{
			if (progress != null)
			{
				((IDisposable)progress).Dispose();
			}
		}
	}
}

