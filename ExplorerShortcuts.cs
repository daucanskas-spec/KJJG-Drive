using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MiestasDrive;

internal static class ExplorerShortcuts
{
	private const int YellowTheme = 0;

	private const int FluentTheme = 4;

	private const int CircleTheme = 5;

	private const int MaximumIconSize = 1048576;

	internal static readonly Dictionary<string, string> FolderNames = new Dictionary<string, string>
	{
		{ "monitor", "Darbalaukis" },
		{ "paper", "Dokumentai" },
		{ "photo", "Paveikslėliai" },
		{ "lock", "Mano failai" },
		{ "people", "Teams pokalbių failai" }
	};

	internal static readonly string[] ThemeNames = new string[6] { "Geltona", "Bordo", "Mėlyna", "Smaragdinė", "Fluent", "Apskritimas" };

	internal static readonly string[] ThemeLabels = new string[6] { "Geltoni aplankai", "Bordo aplankas", "Mėlyna plytelė", "Smaragdinis skydas", "Microsoft Fluent", "Spalvoti apskritimai" };

	private static readonly Dictionary<string, Color> DefaultColors = new Dictionary<string, Color>
	{
		{
			"monitor",
			Color.FromArgb(29, 86, 159)
		},
		{
			"paper",
			Color.FromArgb(39, 101, 178)
		},
		{
			"photo",
			Color.FromArgb(101, 70, 167)
		},
		{
			"lock",
			Color.FromArgb(18, 115, 91)
		},
		{
			"people",
			Color.FromArgb(76, 80, 175)
		}
	};

	private static readonly Regex CustomChoice = new Regex("\\Acustom-[0-9A-F]{64}\\z", RegexOptions.CultureInvariant);

	internal static void RegisterShareShortcut(string executable)
	{
		try
		{
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.SendTo);
			Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
			if (!string.IsNullOrEmpty(folderPath) && Directory.Exists(folderPath) && !(typeFromProgID == null))
			{
				dynamic val = Activator.CreateInstance(typeFromProgID);
				dynamic val2 = val.CreateShortcut(Path.Combine(folderPath, "KJJG - Sukurti viešą nuorodą.lnk"));
				val2.TargetPath = executable;
				val2.Arguments = "--share-file";
				val2.WorkingDirectory = Path.GetDirectoryName(executable);
				val2.IconLocation = executable + ",0";
				val2.Save();
			}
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

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern void SHChangeNotify(int change, uint flags, string item, IntPtr secondItem);

	internal static void RefreshDriveIcons(string letter)
	{
		string path = letter + "\\";
		string[] array = new string[10] { "Darbalaukis", "Desktop", "failai", "Mano failai", "Dokumentai", "Documents", "Paveikslėliai", "Pictures", "„Microsoft Teams“ pokalbių failai", "Microsoft Teams Chat Files" };
		foreach (string path2 in array)
		{
			string text = Path.Combine(path, path2);
			if (Directory.Exists(text))
			{
				SHChangeNotify(8192, 5u, text, IntPtr.Zero);
			}
		}
	}

	private static string Digest(byte[] bytes)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(bytes)).Replace("-", "");
	}

	private static string CustomPath(string profileDirectory, string choice)
	{
		return Path.Combine(profileDirectory, "icons", choice + ".ico");
	}

	internal static byte[] ReadCustomIcon(string path)
	{
		try
		{
			using FileStream fileStream = File.OpenRead(path);
			using BinaryReader binaryReader = new BinaryReader(fileStream);
			if (fileStream.Length < 22 || fileStream.Length > 1048576)
			{
				throw new IOException("Pasirinkite tinkamą .ico failą iki 1 MB.");
			}
			byte[] array = binaryReader.ReadBytes((int)fileStream.Length);
			using (DecodeIcon(array))
			{
			}
			return array;
		}
		catch (ArgumentException innerException)
		{
			throw new IOException("Nepavyko perskaityti .ico piktogramos.", innerException);
		}
	}

	private static Bitmap DecodeIcon(byte[] data)
	{
		using MemoryStream memoryStream = new MemoryStream(data);
		using BinaryReader binaryReader = new BinaryReader(memoryStream);
		if (memoryStream.Length < 22 || binaryReader.ReadUInt16() != 0 || binaryReader.ReadUInt16() != 1)
		{
			throw new IOException("Netinkamas .ico formatas.");
		}
		int num = binaryReader.ReadUInt16();
		int num2 = 6 + num * 16;
		if (num == 0 || num2 > data.Length)
		{
			throw new IOException("Netinkamas .ico formatas.");
		}
		int num3 = int.MaxValue;
		int num4 = 0;
		int num5 = 0;
		for (int i = 0; i < num; i++)
		{
			int num6 = 6 + 16 * i;
			int num7 = ((data[num6] == 0) ? 256 : data[num6]);
			int num8 = ((data[num6 + 1] == 0) ? 256 : data[num6 + 1]);
			int num9 = BitConverter.ToInt32(data, num6 + 8);
			int num10 = BitConverter.ToInt32(data, num6 + 12);
			if (num9 < 8 || num10 < num2 || num10 > data.Length - num9)
			{
				throw new IOException("Netinkamas .ico piktogramos kadras.");
			}
			int num11 = Math.Abs(num7 - 64) + Math.Abs(num8 - 64);
			if (num11 < num3)
			{
				num3 = num11;
				num4 = num10;
				num5 = num9;
			}
		}
		if (num5 >= 24 && data[num4] == 137 && data[num4 + 1] == 80 && data[num4 + 2] == 78 && data[num4 + 3] == 71)
		{
			for (int j = 16; j <= 20; j += 4)
			{
				int num12 = num4 + j;
				if (data[num12] != 0 || data[num12 + 1] != 0 || ((data[num12 + 2] << 8) | data[num12 + 3]) > 256)
				{
					throw new IOException("Piktogramos matmenys negali viršyti 256 × 256.");
				}
			}
			using MemoryStream stream = new MemoryStream(data, num4, num5, writable: false);
			using Image original = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
			return new Bitmap(original);
		}
		memoryStream.Position = 0L;
		using Icon icon = new Icon(memoryStream, new Size(64, 64));
		return icon.ToBitmap();
	}

	internal static string StoreCustomIcon(string profileDirectory, byte[] data)
	{
		string text = "custom-" + Digest(data);
		WriteIcon(CustomPath(profileDirectory, text), delegate(string path)
		{
			File.WriteAllBytes(path, data);
		});
		return text;
	}

	internal static string ResolveChoice(string profileDirectory, string choice)
	{
		if (string.IsNullOrEmpty(choice) || choice == "Numatytoji")
		{
			return ThemeNames[0];
		}
		if (Array.IndexOf(ThemeNames, choice) >= 0)
		{
			return choice;
		}
		return (CustomChoice.IsMatch(choice) && File.Exists(CustomPath(profileDirectory, choice))) ? choice : ThemeNames[0];
	}

	internal static Bitmap Preview(string profileDirectory, string symbol, string choice, byte[] imported)
	{
		if (imported != null)
		{
			return DecodeIcon(imported);
		}
		int num = Array.IndexOf(ThemeNames, ResolveChoice(profileDirectory, choice));
		return (num < 0) ? DecodeIcon(ReadCustomIcon(CustomPath(profileDirectory, choice))) : DrawIcon(symbol, num);
	}

	internal static string PrepareIcons(string profileDirectory, IDictionary<string, string> choices = null)
	{
		var array = FolderNames.Keys.Select(delegate(string symbol)
		{
			string value = null;
			if (choices != null)
			{
				choices.TryGetValue(symbol, out value);
			}
			return new
			{
				Symbol = symbol,
				Choice = ResolveChoice(profileDirectory, value)
			};
		}).OrderBy(anon => anon.Symbol, StringComparer.Ordinal).ToArray();
		string text = Path.Combine(profileDirectory, "icons", Digest(Encoding.UTF8.GetBytes("silhouettes|" + string.Join("|", array.Select(anon => anon.Symbol + "=" + anon.Choice)))));
		var array2 = array;
		foreach (var item in array2)
		{
			string path = Path.Combine(text, item.Symbol + ".ico");
			int theme = Array.IndexOf(ThemeNames, item.Choice);
			if (theme < 0)
			{
				WriteIcon(path, delegate(string temporary)
				{
					File.Copy(CustomPath(profileDirectory, item.Choice), temporary);
				});
			}
			else
			{
				WriteIcon(path, delegate(string temporary)
				{
					CreateIcon(temporary, item.Symbol, theme);
				});
			}
		}
		return text;
	}

	private static void WriteIcon(string path, Action<string> write)
	{
		if (File.Exists(path))
		{
			return;
		}
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		string text = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			write(text);
			try
			{
				File.Move(text, path);
			}
			catch (IOException)
			{
				if (!File.Exists(path))
				{
					throw;
				}
			}
		}
		finally
		{
			File.Delete(text);
		}
	}

	internal static string Create(string root, string profileDirectory, IDictionary<string, string> choices = null)
	{
		string text = Path.Combine(profileDirectory, "Aplankų nuorodos");
		string path = PrepareIcons(profileDirectory, choices);
		Directory.CreateDirectory(text);
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		if (typeFromProgID == null)
		{
			throw new IOException("„Windows“ nuorodų kūrimo paslauga nepasiekiama.");
		}
		dynamic val = Activator.CreateInstance(typeFromProgID);
		var array = new[]
		{
			new
			{
				Label = "Darbalaukis",
				Names = new string[2] { "Darbalaukis", "Desktop" },
				Symbol = "monitor"
			},
			new
			{
				Label = "Dokumentai",
				Names = new string[2] { "Dokumentai", "Documents" },
				Symbol = "paper"
			},
			new
			{
				Label = "Paveikslėliai",
				Names = new string[2] { "Paveikslėliai", "Pictures" },
				Symbol = "photo"
			},
			new
			{
				Label = "Mano failai",
				Names = new string[2] { "Mano failai", "failai" },
				Symbol = "lock"
			},
			new
			{
				Label = "Teams pokalbių failai",
				Names = new string[2] { "„Microsoft Teams“ pokalbių failai", "Microsoft Teams Chat Files" },
				Symbol = "people"
			}
		};
		var array2 = array;
		foreach (var anon in array2)
		{
			string text2 = anon.Names.Select((string name) => Path.Combine(root, name)).FirstOrDefault(Directory.Exists);
			string text3 = Path.Combine(text, anon.Label + ".lnk");
			if (text2 == null)
			{
				if (File.Exists(text3))
				{
					File.Delete(text3);
				}
				continue;
			}
			string text4 = Path.Combine(path, anon.Symbol + ".ico");
			dynamic val2 = val.CreateShortcut(text3);
			val2.TargetPath = text2;
			val2.WorkingDirectory = text2;
			val2.IconLocation = text4 + ",0";
			val2.Save();
		}
		return text;
	}

	internal static string CreateRecycleShortcut(string profileDirectory, string profileKey, string executable)
	{
		string path = Path.Combine(profileDirectory, "icons");
		string text = Path.Combine(path, "recycle-kjjg.ico");
		WriteIcon(text, delegate(string temporary)
		{
			using Stream stream = typeof(ExplorerShortcuts).Assembly.GetManifestResourceStream("KJJG-Recycle.ico");
			using FileStream destination = File.Create(temporary);
			stream.CopyTo(destination);
		});
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		if (typeFromProgID == null)
		{
			throw new IOException("„Windows“ nuorodų kūrimo paslauga nepasiekiama.");
		}
		dynamic val = Activator.CreateInstance(typeFromProgID);
		string text2 = Path.Combine(path, "OneDrive šiukšlinė.lnk");
		string text3 = Path.Combine(path, Guid.NewGuid().ToString("N") + ".lnk");
		try
		{
			dynamic val2 = val.CreateShortcut(text3);
			val2.TargetPath = executable;
			val2.WorkingDirectory = Path.GetDirectoryName(executable);
			val2.Arguments = "--onedrive-recycle-bin " + profileKey;
			val2.IconLocation = text + ",0";
			val2.Description = "Atverti „OneDrive“ šiukšlinę naršyklėje";
			val2.Save();
			if (File.Exists(text2))
			{
				File.Replace(text3, text2, null);
			}
			else
			{
				File.Move(text3, text2);
			}
			return text2;
		}
		finally
		{
			File.Delete(text3);
		}
	}

	private static Bitmap DrawIcon(string symbol, int theme)
	{
		if (theme == 4 || theme == 0)
		{
			string text = ((theme == 0) ? "KJJG.Fluent.Yellow." : "KJJG.Fluent.");
			using Stream stream = typeof(ExplorerShortcuts).Assembly.GetManifestResourceStream(text + symbol + ".png");
			using Image original = Image.FromStream(stream);
			return new Bitmap(original);
		}
		Bitmap bitmap = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			Pen pen = new Pen(Color.White, 7f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using Pen pen2 = pen;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			graphics.ScaleTransform(2f, 2f);
			DrawSilhouette(graphics, theme, DefaultColors[symbol]);
			switch (symbol)
			{
			case "monitor":
				graphics.DrawRectangle(pen2, 35, 38, 58, 40);
				graphics.DrawLine(pen2, 64, 78, 64, 91);
				graphics.DrawLine(pen2, 49, 91, 79, 91);
				break;
			case "paper":
				graphics.DrawPolygon(pen2, new Point[5]
				{
					new Point(43, 35),
					new Point(70, 35),
					new Point(86, 51),
					new Point(86, 93),
					new Point(43, 93)
				});
				graphics.DrawLine(pen2, 54, 64, 75, 64);
				graphics.DrawLine(pen2, 54, 76, 75, 76);
				break;
			case "photo":
				graphics.DrawRectangle(pen2, 35, 41, 58, 46);
				graphics.DrawLines(pen2, new Point[5]
				{
					new Point(39, 81),
					new Point(56, 61),
					new Point(69, 74),
					new Point(78, 66),
					new Point(91, 80)
				});
				break;
			case "lock":
				graphics.DrawArc(pen2, 50, 34, 28, 37, 180, 180);
				graphics.DrawRectangle(pen2, 43, 56, 42, 34);
				graphics.DrawLine(pen2, 64, 69, 64, 77);
				break;
			case "people":
				graphics.DrawEllipse(pen2, 44, 37, 25, 25);
				graphics.DrawArc(pen2, 34, 65, 45, 37, 180, 180);
				graphics.DrawArc(pen2, 73, 43, 17, 18, 272, 177);
				graphics.DrawArc(pen2, 73, 66, 23, 31, 275, 84);
				break;
			}
		}
		return bitmap;
	}

	private static void DrawSilhouette(Graphics graphic, int theme, Color defaultColor)
	{
		if (theme == 5)
		{
			using (SolidBrush brush = new SolidBrush(defaultColor))
			{
				graphic.FillEllipse(brush, 8, 8, 112, 112);
				return;
			}
		}
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			Color color;
			Color color2;
			switch (theme)
			{
			case 1:
			{
				color = Color.FromArgb(169, 65, 103);
				color2 = AppLayout.DeepWine;
				using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(118, 33, 72)))
				{
					graphic.FillPolygon(brush2, new Point[6]
					{
						new Point(9, 108),
						new Point(9, 19),
						new Point(49, 19),
						new Point(61, 31),
						new Point(119, 31),
						new Point(119, 108)
					});
				}
				graphicsPath.AddPolygon(new Point[7]
				{
					new Point(12, 42),
					new Point(118, 42),
					new Point(122, 49),
					new Point(115, 108),
					new Point(107, 114),
					new Point(18, 114),
					new Point(9, 108)
				});
				using (Pen linePen = new Pen(Color.FromArgb(239, 154, 189), 2f))
				{
					graphic.DrawLine(linePen, 15, 36, 113, 36);
				}
				break;
			}
			case 2:
				color = Color.FromArgb(62, 155, 232);
				color2 = Color.FromArgb(17, 61, 127);
				graphicsPath.AddArc(12, 11, 34, 34, 180f, 90f);
				graphicsPath.AddArc(82, 11, 34, 34, 270f, 90f);
				graphicsPath.AddArc(82, 81, 34, 34, 0f, 90f);
				graphicsPath.AddArc(12, 81, 34, 34, 90f, 90f);
				break;
			default:
				color = Color.FromArgb(36, 166, 133);
				color2 = Color.FromArgb(9, 70, 59);
				graphicsPath.AddPolygon(new Point[8]
				{
					new Point(64, 5),
					new Point(113, 24),
					new Point(109, 72),
					new Point(93, 98),
					new Point(64, 122),
					new Point(35, 98),
					new Point(19, 72),
					new Point(15, 24)
				});
				break;
			}
			graphicsPath.CloseFigure();
			using (LinearGradientBrush brush3 = new LinearGradientBrush(graphicsPath.GetBounds(), color, color2, 52f))
			{
				graphic.FillPath(brush3, graphicsPath);
			}
			using Pen pen = new Pen(Color.FromArgb(105, Color.White), 2f);
			graphic.DrawPath(pen, graphicsPath);
		}
		if (theme == 1)
		{
			graphic.TranslateTransform(0f, 12f);
		}
		if (theme == 3)
		{
			graphic.TranslateTransform(7f, 3f);
			graphic.ScaleTransform(0.89f, 0.89f);
		}
	}

	private static void CreateIcon(string path, string symbol, int theme)
	{
		using Bitmap shape = DrawIcon(symbol, theme);
		SaveIcon(path, shape);
	}

	private static void SaveIcon(string path, Bitmap shape)
	{
		using MemoryStream memoryStream = new MemoryStream();
		shape.Save(memoryStream, ImageFormat.Png);
		using BinaryWriter binaryWriter = new BinaryWriter(File.Create(path));
		binaryWriter.Write((ushort)0);
		binaryWriter.Write((ushort)1);
		binaryWriter.Write((ushort)1);
		binaryWriter.Write(0);
		binaryWriter.Write((ushort)1);
		binaryWriter.Write((ushort)32);
		binaryWriter.Write((int)memoryStream.Length);
		binaryWriter.Write(22);
		binaryWriter.Write(memoryStream.ToArray());
	}
}



