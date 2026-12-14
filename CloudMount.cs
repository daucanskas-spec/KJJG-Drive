using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MiestasDrive;

internal sealed class CloudMount : IDisposable
{
	internal const string Profile = "KJJG:";

	internal const string OneDriveAccountPicker = "https://login.microsoftonline.com/common/oauth2/v2.0/authorize?prompt=select_account";

	internal static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KJJG-OneDrive-Drive");

	private readonly CloudProfile profile;

	private readonly JavaScriptSerializer json = new JavaScriptSerializer();

	private Process service;

	private string authorization;

	private string endpoint;

	private string mountedLetter;

	private string mountedTarget;

	internal static string Engine => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rclone.exe");

	private string Config => Path.Combine(profile.Directory, "onedrive.conf");

	internal CloudMount(CloudProfile profile)
	{
		this.profile = profile;
	}

	internal static void PrepareStorage()
	{
		SecurityIdentifier user = WindowsIdentity.GetCurrent().User;
		DirectorySecurity directorySecurity = new DirectorySecurity();
		directorySecurity.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
		SecurityIdentifier[] array = new SecurityIdentifier[2]
		{
			user,
			new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null)
		};
		foreach (SecurityIdentifier identity in array)
		{
			directorySecurity.AddAccessRule(new FileSystemAccessRule(identity, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
		}
		Directory.CreateDirectory(Data, directorySecurity);
		Directory.SetAccessControl(Data, directorySecurity);
	}

	internal static bool HasWinFsp()
	{
		return Platform.HasWinFsp();
	}

	internal Process StartSignIn()
	{
		PrepareStorage();
		Directory.CreateDirectory(profile.Directory);
		string text = ((profile.Provider == "onedrive") ? ("onedrive access_scopes \"Files.ReadWrite offline_access\" auth_url " + Quote("https://login.microsoftonline.com/common/oauth2/v2.0/authorize?prompt=select_account")) : "drive scope drive");
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Engine, "config create KJJG " + text + " config_template_file " + Quote(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Prisijungimas.html")) + " --no-output --config " + Quote(Config));
		processStartInfo.UseShellExecute = true;
		processStartInfo.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
		ProcessStartInfo startInfo = processStartInfo;
		return Process.Start(startInfo);
	}

	internal void DiscardUnregisteredSignIn()
	{
		File.Delete(Config);
	}

	private static string Quote(string value)
	{
		return "\"" + value.Replace("\"", "\\\"") + "\"";
	}

	internal void Start(bool forMount = false)
	{
		if (service != null && !service.HasExited)
		{
			return;
		}
		if (!File.Exists(Engine))
		{
			throw new IOException("Trūksta rclone.exe. Išskleiskite visą programėlės ZIP paketą į vieną aplanką.");
		}
		PrepareStorage();
		string text;
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			byte[] array = new byte[32];
			randomNumberGenerator.GetBytes(array);
			text = Convert.ToBase64String(array);
		}
		TcpListener tcpListener = new TcpListener(IPAddress.Loopback, 0);
		int port;
		try
		{
			tcpListener.Start();
			port = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
		}
		finally
		{
			tcpListener.Stop();
		}
		endpoint = "http://127.0.0.1:" + port + "/";
		authorization = "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes("kjjg:" + text));
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Engine, "rcd --rc-addr 127.0.0.1:" + port + " --log-level ERROR --config " + Quote(Config) + " --cache-dir " + Quote(Path.Combine(profile.Directory, "cache")));
		processStartInfo.CreateNoWindow = true;
		processStartInfo.UseShellExecute = false;
		ProcessStartInfo processStartInfo2 = processStartInfo;
		processStartInfo2.EnvironmentVariables["RCLONE_RC_USER"] = "kjjg";
		processStartInfo2.EnvironmentVariables["RCLONE_RC_PASS"] = text;
		processStartInfo2.EnvironmentVariables["KJJG_SAFE_UNMOUNT"] = "1";
		processStartInfo2.EnvironmentVariables.Remove("KJJG_FOLDER_ICONS");
		processStartInfo2.EnvironmentVariables.Remove("KJJG_RECYCLE_SHORTCUT");
		if (profile.Provider == "onedrive")
		{
			processStartInfo2.EnvironmentVariables["KJJG_FOLDER_ICONS"] = ExplorerShortcuts.PrepareIcons(profile.Directory, profile.FolderIcons);
			if (forMount)
			{
				try
				{
					processStartInfo2.EnvironmentVariables["KJJG_RECYCLE_SHORTCUT"] = ExplorerShortcuts.CreateRecycleShortcut(profile.Directory, profile.Key, Application.ExecutablePath);
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
				catch (COMException)
				{
				}
			}
		}
		service = Process.Start(processStartInfo2);
		for (int i = 0; i < 30; i++)
		{
			if (service.HasExited)
			{
				break;
			}
			try
			{
				if (Convert.ToInt32(Request("core/pid", null, 800)["pid"]) == service.Id)
				{
					return;
				}
				throw new IOException("Vietinė disko paslauga nepatvirtinta.");
			}
			catch (WebException)
			{
				Thread.Sleep(100);
			}
		}
		Stop();
		throw new IOException("Nepavyko paleisti vietinės disko paslaugos.");
	}

	internal Dictionary<string, object> Request(string operation, object parameters = null, int timeout = 25000)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(endpoint + operation);
		httpWebRequest.Proxy = null;
		httpWebRequest.AllowAutoRedirect = false;
		httpWebRequest.Method = "POST";
		httpWebRequest.Headers[HttpRequestHeader.Authorization] = authorization;
		int timeout2 = (httpWebRequest.ReadWriteTimeout = timeout);
		httpWebRequest.Timeout = timeout2;
		httpWebRequest.ContentType = "application/json";
		byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(parameters ?? new { }));
		httpWebRequest.ContentLength = bytes.Length;
		using (Stream stream = httpWebRequest.GetRequestStream())
		{
			stream.Write(bytes, 0, bytes.Length);
		}
		using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
		using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
		return json.Deserialize<Dictionary<string, object>>(streamReader.ReadToEnd());
	}

	internal void Mount(string letter)
	{
		if (!Drive.ValidLetter(letter) || Drive.Target(letter) != null)
		{
			throw new IOException("Pasirinkite laisvą disko raidę.");
		}
		if (!HasWinFsp())
		{
			throw new IOException("Virtualiam diskui pirmiausia įdiekite „WinFsp“.");
		}
		Request("mount/mount", new
		{
			fs = "KJJG:",
			mountPoint = letter,
			mountType = "cmount",
			volname = ((profile.Provider == "onedrive") ? "OneDrive" : "Google Drive") + " " + letter[0],
			vfs_cache_mode = "full",
			vfs_cache_max_size = "5G",
			vfs_cache_max_age = "24h",
			file_perms = "0600",
			dir_perms = "0700"
		}, 55000);
		mountedLetter = letter;
		mountedTarget = Drive.Target(letter);
		EnsurePersonal(letter + "\\", profile.Provider);
	}

	internal bool OwnsDrive(string letter)
	{
		return mountedTarget != null && mountedLetter == letter && string.Equals(mountedTarget, Drive.Target(letter), StringComparison.OrdinalIgnoreCase);
	}

	internal static string CreatePublicFileLink(string provider, string remote, Func<string, object, int, Dictionary<string, object>> request)
	{
		Dictionary<string, object> dictionary = request("vfs/queue", null, 10000);
		object value2;
		if (dictionary.TryGetValue("queue", out var value) && value is IEnumerable)
		{
			foreach (object item in (IEnumerable)value)
			{
				if (item is IDictionary<string, object> dictionary2 && dictionary2.TryGetValue("name", out value2) && string.Equals(value2 as string, remote, StringComparison.OrdinalIgnoreCase))
				{
					throw new IOException("Failas dar įkeliamas. Palaukite, kol įkėlimas baigsis.");
				}
			}
		}
		Dictionary<string, object> dictionary3 = request("operations/stat", new
		{
			fs = "KJJG:",
			remote = remote,
			opt = new
			{
				filesOnly = true
			}
		}, 15000);
		if (!dictionary3.TryGetValue("item", out var value3) || !(value3 is IDictionary<string, object>) || !((IDictionary<string, object>)value3).TryGetValue("IsDir", out var value4) || !object.Equals(value4, false))
		{
			throw new IOException("Failo debesyje nerasta. Patikrinkite, ar baigėsi įkėlimas.");
		}
		if (provider == "drive")
		{
			int num = remote.LastIndexOf('/');
			Dictionary<string, object> dictionary4 = request("operations/list", new
			{
				fs = "KJJG:",
				remote = ((num < 0) ? "" : remote.Substring(0, num)),
				opt = new
				{
					noMimeType = true,
					noModTime = true
				}
			}, 25000);
			int num2 = 0;
			if (dictionary4.TryGetValue("list", out var value5) && value5 is IEnumerable)
			{
				string b = remote.Substring(num + 1);
				foreach (object item2 in (IEnumerable)value5)
				{
					if (item2 is IDictionary<string, object> dictionary5 && dictionary5.TryGetValue("Name", out value2) && string.Equals(value2 as string, b, StringComparison.OrdinalIgnoreCase))
					{
						num2++;
					}
				}
			}
			if (num2 != 1)
			{
				throw new IOException("„Google Drive“ nepavyko vienareikšmiškai rasti šio failo. Patikrinkite, ar aplanke nėra to paties pavadinimo elementų.");
			}
		}
		string fs = ((provider == "onedrive") ? "KJJG,link_scope=anonymous,link_type=view:" : "KJJG:");
		Dictionary<string, object> dictionary6 = request("operations/publiclink", new { fs, remote }, 45000);
		if (!dictionary6.TryGetValue("url", out var value6) || !Uri.TryCreate(value6 as string, UriKind.Absolute, out var result) || result.Scheme != Uri.UriSchemeHttps)
		{
			throw new IOException("Debesies paslauga nepateikė galiojančios nuorodos.");
		}
		return result.AbsoluteUri;
	}

	internal void Unmount(string letter)
	{
		try
		{
			Request("mount/unmount", new
			{
				mountPoint = letter
			});
		}
		catch (WebException ex)
		{
			if (ex.Response == null)
			{
				throw;
			}
			string text;
			using (WebResponse webResponse = ex.Response)
			{
				using StreamReader streamReader = new StreamReader(webResponse.GetResponseStream());
				text = streamReader.ReadToEnd();
			}
			if (text.Contains("KJJG_OPEN_FILES"))
			{
				throw new IOException("Diske " + letter + " dar atverti failai. Juos užverkite.");
			}
			if (text.Contains("KJJG_PENDING_UPLOADS"))
			{
				throw new IOException("Diskas " + letter + " dar įkelia failus į debesį.");
			}
			if (text.Contains("KJJG_UPLOAD_ERROR"))
			{
				throw new IOException("Diske " + letter + " yra nepavykusių įkėlimų. Patikrinkite interneto ryšį ir debesies talpą.");
			}
			if (text.Contains("KJJG_CACHE_UNAVAILABLE"))
			{
				throw new IOException("Nepavyko patikrinti disko " + letter + " įkėlimo būsenos.");
			}
			throw;
		}
	}

	internal static long GetCount(IDictionary<string, object> result, string name)
	{
		object value;
		long result2;
		return (result.TryGetValue(name, out value) && long.TryParse(Convert.ToString(value), out result2) && result2 >= 0) ? result2 : (-1);
	}

	internal void Stop()
	{
		if (service == null)
		{
			return;
		}
		if (!service.HasExited)
		{
			try
			{
				Request("core/quit", null, 1500);
			}
			catch (WebException)
			{
			}
			if (!service.WaitForExit(2500))
			{
				service.Kill();
			}
		}
		service.Dispose();
		service = null;
	}

	public void Dispose()
	{
		Stop();
	}

	public static void EnsurePersonal(string root, string provider)
	{
		if (provider != "onedrive")
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			try
			{
				if (Directory.Exists(root))
				{
					string path = Path.Combine(root, "Mano failai");
					if (!Directory.Exists(path) && !File.Exists(path))
					{
						Directory.CreateDirectory(path);
					}
					break;
				}
			}
			catch (UnauthorizedAccessException)
			{
				break;
			}
			catch (IOException)
			{
			}
			if (i < 2)
			{
				Thread.Sleep(250);
			}
		}
	}
}

