using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace MiestasDrive;

internal static class DriverSetup
{
	internal const string FileName = "WinFsp-2.2.msi";

	private const string ExpectedHash = "36CE01F9EEDBBE6842B7FB4BEDC79D7D4F71983E8ACEB6877B46A07B331C7E19";

	internal static bool Verify(string package)
	{
		using FileStream inputStream = File.OpenRead(package);
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "") == "36CE01F9EEDBBE6842B7FB4BEDC79D7D4F71983E8ACEB6877B46A07B331C7E19";
	}

	internal static void Ensure()
	{
		if (CloudMount.HasWinFsp())
		{
			return;
		}
		string text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WinFsp-2.2.msi");
		if (!File.Exists(text) || !Verify(text))
		{
			throw new IOException("Trūksta patikrinto „WinFsp“ paketo. Paleiskite KJJG diegiklį dar kartą.");
		}
		int exitCode;
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "msiexec.exe"), "/i \"" + text + "\" /qn /norestart");
			processStartInfo.UseShellExecute = true;
			processStartInfo.Verb = "runas";
			ProcessStartInfo startInfo = processStartInfo;
			using Process process = Process.Start(startInfo);
			process.WaitForExit();
			exitCode = process.ExitCode;
		}
		catch (Win32Exception ex)
		{
			if (ex.NativeErrorCode != 1223)
			{
				throw;
			}
			throw new IOException("„WinFsp“ diegimas atšauktas. Galite bandyti dar kartą.");
		}
		if (exitCode == 3010 || exitCode == 1641)
		{
			throw new IOException("„WinFsp“ įdiegta. Perkraukite kompiuterį ir vėl atverkite KJJG Drive.");
		}
		if (exitCode == 0 && CloudMount.HasWinFsp())
		{
			return;
		}
		throw new IOException("„WinFsp“ diegimas nebaigtas (" + exitCode + "). Bandykite dar kartą arba kreipkitės į IT.");
	}
}

