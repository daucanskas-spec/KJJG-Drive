using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace MiestasDrive;

internal static class OneDriveRecycleBin
{
	internal const string Portal = "https://onedrive.com/";

	internal static string Find(string profileDirectory, Action refreshAuthorization)
	{
		string path = Path.Combine(profileDirectory, "onedrive.conf");
		Dictionary<string, string> dictionary = CloudProfiles.ReadRemoteConfig(path);
		if (!dictionary.TryGetValue("drive_type", out var value))
		{
			return null;
		}
		dictionary.TryGetValue("drive_id", out var value2);
		if (value == "personal")
		{
			return "https://onedrive.live.com/?v=RecycleBin" + (Regex.IsMatch(value2 ?? "", "\\A[0-9a-fA-F]{16}\\z") ? ("&cid=" + value2) : "");
		}
		if ((value != "business" && value != "documentLibrary") || string.IsNullOrEmpty(value2))
		{
			return null;
		}
		string text = ReadRootUrl(dictionary, value2);
		if (text == null && refreshAuthorization != null)
		{
			refreshAuthorization();
			text = ReadRootUrl(CloudProfiles.ReadRemoteConfig(path), value2);
		}
		return FromWorkRoot(text);
	}

	internal static string FromWorkRoot(string webUrl)
	{
		if (!Uri.TryCreate(webUrl, UriKind.Absolute, out var result) || result.Scheme != Uri.UriSchemeHttps || !result.IsDefaultPort || result.UserInfo.Length != 0 || (!result.Host.EndsWith(".sharepoint.com", StringComparison.OrdinalIgnoreCase) && !result.Host.Equals("onedrive.cloud.microsoft", StringComparison.OrdinalIgnoreCase)))
		{
			return null;
		}
		if (!webUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		int num = webUrl.IndexOfAny(new char[3] { '/', '?', '#' }, "https://".Length);
		if (num < 0 || webUrl[num] != '/')
		{
			return null;
		}
		string text = webUrl.Substring(num + 1).Split(new char[2] { '?', '#' }, 2)[0];
		string[] array = text.Split('/');
		if (array.Length < 2 || (!array[0].Equals("personal", StringComparison.OrdinalIgnoreCase) && !array[0].Equals("sites", StringComparison.OrdinalIgnoreCase) && !array[0].Equals("teams", StringComparison.OrdinalIgnoreCase)))
		{
			return null;
		}
		string text2 = Uri.UnescapeDataString(array[1]);
		if (string.IsNullOrWhiteSpace(text2) || text2.IndexOfAny(new char[5] { '/', '\\', '?', '#', '%' }) >= 0 || text2 == "." || text2 == "..")
		{
			return null;
		}
		return new Uri(result.GetLeftPart(UriPartial.Authority) + "/" + array[0] + "/" + Uri.EscapeDataString(text2) + "/_layouts/15/RecycleBin.aspx").AbsoluteUri;
	}

	private static string ReadRootUrl(Dictionary<string, string> profile, string driveId)
	{
		if (!profile.TryGetValue("token", out var value) || (profile.TryGetValue("region", out var value2) && value2.Length != 0 && value2 != "global"))
		{
			return null;
		}
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
		javaScriptSerializer.MaxJsonLength = 262144;
		JavaScriptSerializer javaScriptSerializer2 = javaScriptSerializer;
		Dictionary<string, object> dictionary = javaScriptSerializer2.Deserialize<Dictionary<string, object>>(value);
		if (dictionary == null || !dictionary.TryGetValue("access_token", out var value3) || string.IsNullOrWhiteSpace(value3 as string))
		{
			return null;
		}
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://graph.microsoft.com/v1.0/drives/" + Uri.EscapeDataString(driveId) + "/root?$select=webUrl");
		httpWebRequest.AllowAutoRedirect = false;
		int timeout = (httpWebRequest.ReadWriteTimeout = 8000);
		httpWebRequest.Timeout = timeout;
		httpWebRequest.Headers[HttpRequestHeader.Authorization] = "Bearer " + (string)value3;
		try
		{
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			if (httpWebResponse.StatusCode != HttpStatusCode.OK)
			{
				return null;
			}
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
			Dictionary<string, object> dictionary2 = javaScriptSerializer2.Deserialize<Dictionary<string, object>>(streamReader.ReadToEnd());
			object value4;
			return (dictionary2 != null && dictionary2.TryGetValue("webUrl", out value4)) ? (value4 as string) : null;
		}
		catch (WebException ex)
		{
			using (HttpWebResponse httpWebResponse = ex.Response as HttpWebResponse)
			{
				if (httpWebResponse != null && httpWebResponse.StatusCode == HttpStatusCode.Unauthorized)
				{
					return null;
				}
			}
			throw;
		}
	}
}

