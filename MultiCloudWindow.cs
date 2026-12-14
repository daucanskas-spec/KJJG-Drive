using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MiestasDrive;

internal sealed class MultiCloudWindow : Form
{
	private sealed class DashboardCard
	{
		internal CloudProfile Account;

		internal TableLayoutPanel Panel;

		internal Label Identity;

		internal Label Status;

		internal Label Name;

		internal Label Capacity;

		internal Label Copies;

		internal UsageRing Ring;

		internal Button Open;

		internal Button More;
	}

	private sealed class DashboardGrid : Panel
	{
		internal DashboardGrid()
		{
			DoubleBuffered = true;
			Dock = DockStyle.Top;
			base.Margin = Padding.Empty;
			base.Height = 0;
		}

		public override Size GetPreferredSize(Size proposedSize)
		{
			return new Size(0, base.Height);
		}
	}

	private sealed class RoundedDashboardPanel : TableLayoutPanel
	{
		internal RoundedDashboardPanel()
		{
			DoubleBuffered = true;
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			Rectangle clientRectangle = base.ClientRectangle;
			if (clientRectangle.Width < 20 || clientRectangle.Height < 20)
			{
				base.OnPaintBackground(e);
				return;
			}
			using (SolidBrush brush = new SolidBrush(CardCanvas))
			{
				e.Graphics.FillRectangle(brush, clientRectangle);
			}
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using GraphicsPath graphicsPath = new GraphicsPath();
			graphicsPath.AddArc(0, 0, 24, 24, 180f, 90f);
			graphicsPath.AddArc(clientRectangle.Right - 24 - 1, 0, 24, 24, 270f, 90f);
			graphicsPath.AddArc(clientRectangle.Right - 24 - 1, clientRectangle.Bottom - 24 - 1, 24, 24, 0f, 90f);
			graphicsPath.AddArc(0, clientRectangle.Bottom - 24 - 1, 24, 24, 90f, 90f);
			graphicsPath.CloseFigure();
			using (SolidBrush brush2 = new SolidBrush(BackColor))
			{
				e.Graphics.FillPath(brush2, graphicsPath);
			}
			using Pen pen = new Pen(CardTrack);
			e.Graphics.DrawPath(pen, graphicsPath);
		}
	}

	private sealed class UsageRing : Control
	{
		private double? percentage;

		private Color accent;

		private string loadingText;

		internal bool IsLoading => loadingText != null;

		internal UsageRing()
		{
			DoubleBuffered = true;
			BackColor = CardPanel;
		}

		internal void SetUsage(double? value, Color color, string loading)
		{
			double? num = percentage;
			double? num2 = value;
			if (num.GetValueOrDefault() != num2.GetValueOrDefault() || num.HasValue != num2.HasValue || !(accent == color) || !(loadingText == loading))
			{
				percentage = value;
				accent = color;
				loadingText = loading;
				base.AccessibleName = loading ?? (value.HasValue ? ("Užimta " + value.Value + " procentų") : "Užimtumas nežinomas");
				Invalidate();
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			float num = Math.Min(base.Width, base.Height) - 13;
			if (num <= 0f)
			{
				return;
			}
			RectangleF rect = new RectangleF(((float)base.Width - num) / 2f, ((float)base.Height - num) / 2f, num, num);
			using (Pen pen = new Pen(CardTrack, 6f))
			{
				e.Graphics.DrawEllipse(pen, rect);
			}
			if (IsLoading)
			{
				float startAngle = (float)((Environment.TickCount & 0x7FFFFFFF) % 1100) * (18f / 55f);
				Pen pen2 = new Pen(accent, 6f);
				pen2.StartCap = LineCap.Round;
				pen2.EndCap = LineCap.Round;
				using Pen pen3 = pen2;
				e.Graphics.DrawArc(pen3, rect, startAngle, 110f);
				return;
			}
			if (percentage > 0.0)
			{
				Pen pen4 = new Pen(accent, 6f);
				pen4.StartCap = LineCap.Round;
				pen4.EndCap = LineCap.Round;
				using Pen pen5 = pen4;
				e.Graphics.DrawArc(pen5, rect, -90f, (float)(percentage.Value * 3.6));
			}
			TextRenderer.DrawText(e.Graphics, percentage.HasValue ? (percentage.Value.ToString("0.#", CultureInfo.GetCultureInfo("lt-LT")) + "%") : "—", Font, base.ClientRectangle, CardText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}
	}

	private sealed class LoadingTrack : Control
	{
		internal LoadingTrack()
		{
			DoubleBuffered = true;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			using (SolidBrush brush = new SolidBrush(CardTrack))
			{
				e.Graphics.FillRectangle(brush, base.ClientRectangle);
			}
			int num = Math.Max(1, base.Width / 5);
			int num2 = (Environment.TickCount & 0x7FFFFFFF) % 1250;
			int num3 = (int)((long)(base.Width + num) * (long)num2 / 1250) - num;
			using SolidBrush brush2 = new SolidBrush(AppLayout.Wine);
			e.Graphics.FillRectangle(brush2, num3, 0, num, base.Height);
		}
	}

	private sealed class CapacityGraphic : Control
	{
		private double free;

		private double capacity;

		internal CapacityGraphic()
		{
			DoubleBuffered = true;
			BackColor = CardPanel;
		}

		internal void SetCapacity(double freeBytes, double total)
		{
			if (free != freeBytes || capacity != total)
			{
				free = freeBytes;
				capacity = total;
				Invalidate();
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			if (capacity <= 0.0)
			{
				return;
			}
			float num = (float)((double)base.Width * (capacity - free) / capacity);
			using (SolidBrush brush = new SolidBrush(CardTrack))
			{
				e.Graphics.FillRectangle(brush, base.ClientRectangle);
			}
			using SolidBrush brush2 = new SolidBrush(AppLayout.Wine);
			e.Graphics.FillRectangle(brush2, 0f, 0f, num, base.Height);
		}
	}

	private sealed class CopyList : ListView
	{
		internal CopyList()
		{
			DoubleBuffered = true;
		}
	}

	private sealed class MenuColors : ProfessionalColorTable
	{
		public override Color ToolStripDropDownBackground => Color.White;

		public override Color MenuItemSelected => AppLayout.RoseTint;

		public override Color MenuItemBorder => AppLayout.Border;

		public override Color MenuBorder => AppLayout.Border;
	}

	private sealed class UsageBar : Control
	{
		private int value;

		internal Color TrackColor = AppLayout.RoseTint;

		internal Color FillColor = AppLayout.Wine;

		public int Value
		{
			get
			{
				return value;
			}
			set
			{
				if (this.value != value)
				{
					this.value = value;
					base.AccessibleDescription = value + " % užimta";
					Invalidate();
				}
			}
		}

		internal UsageBar()
		{
			base.AccessibleRole = AccessibleRole.ProgressBar;
			DoubleBuffered = true;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			using (SolidBrush brush = new SolidBrush(TrackColor))
			{
				using SolidBrush brush2 = new SolidBrush(FillColor);
				e.Graphics.FillRectangle(brush, base.ClientRectangle);
				e.Graphics.FillRectangle(brush2, 0, 0, base.Width * value / 100, base.Height);
			}
			base.OnPaint(e);
		}
	}

	private const double BytesPerGigabyte = 1073741824.0;

	private readonly Dictionary<string, long[]> overviewQuotas = new Dictionary<string, long[]>();

	private readonly Dictionary<string, DateTime> copyTimes = new Dictionary<string, DateTime>();

	private readonly List<string> activityEntries = new List<string>();

	private readonly Button[] navigationButtons = new Button[5];

	private readonly Label driveCount = new Label();

	private readonly Label activityText = new Label();

	private TableLayoutPanel overview;

	private TableLayoutPanel overviewSplit;

	private TableLayoutPanel overviewDetails;

	private TableLayoutPanel activityPage;

	private TableLayoutPanel pageBody;

	private TableLayoutPanel emptyOverview;

	private Button overviewAdd;

	private Button overviewDetachAll;

	private bool wideOverview;

	private bool overviewResizeQueued;

	private bool updatingOverviewSelection;

	private bool showDiskDetails;

	private bool navigationLayoutQueued;

	private bool pendingOverviewRefresh;

	private int overviewLayoutWidth;

	private Action layoutNavigation;

	private int currentPage;

	private ListBox overviewDisks;

	private Label detailName;

	private Label detailIdentity;

	private Label detailStatus;

	private Label detailCapacity;

	private Label detailCopies;

	private UsageBar detailBar;

	private Button detailOpen;

	private Button detailRecycleBin;

	private Button detailDetach;

	private Button detailManageCopies;

	private Button detailRefresh;

	private static readonly Color CardCanvas = Color.FromArgb(247, 244, 243);

	private static readonly Color CardPanel = Color.White;

	private static readonly Color CardHover = Color.FromArgb(243, 237, 239);

	private static readonly Color CardText = Color.FromArgb(37, 29, 33);

	private static readonly Color CardMuted = Color.FromArgb(91, 77, 84);

	private static readonly Color CardTrack = Color.FromArgb(228, 218, 223);

	private readonly List<DashboardCard> dashboardCards = new List<DashboardCard>();

	private TableLayoutPanel cardOverview;

	private TableLayoutPanel cardSummary;

	private TableLayoutPanel cardSummaryValue;

	private TableLayoutPanel cardSummaryGraph;

	private TableLayoutPanel cardHeader;

	private TableLayoutPanel cardHeading;

	private DashboardGrid cardGrid;

	private FlowLayoutPanel cardActions;

	private Label cardCount;

	private Label cardFree;

	private Label cardCapacityTitle;

	private Label cardCapacityNote;

	private Button cardAdd;

	private Button cardDetachAll;

	private Button cardDetails;

	private CapacityGraphic cardCapacityBar;

	private bool cardSummaryWide;

	private bool cardHeaderWide;

	private readonly ComboBox copyAccount = new ComboBox();

	private readonly CopyList copyList = new CopyList();

	private readonly Label copyDestination = new Label();

	private readonly Label copyEmpty = new Label();

	private TableLayoutPanel copiesPage;

	private Button addCopyFiles;

	private Button addCopyFolder;

	private Button removeCopySources;

	private bool updatingCopyAccount;

	private readonly ComboBox accounts = new ComboBox();

	private readonly ComboBox letters = new ComboBox();

	private readonly CheckBox startup = new CheckBox();

	private readonly CheckBox autoLaunch = new CheckBox();

	private readonly CheckBox autoCopy = new CheckBox();

	private readonly Label copyInfo = new Label();

	private readonly Timer copyTimer = new Timer
	{
		Interval = 5000
	};

	private readonly Timer loadingAnimation = new Timer
	{
		Interval = 65
	};

	private readonly Label quota = new Label();

	private readonly Label usage = new Label();

	private readonly Label status = new Label();

	private readonly Label connection = new Label();

	private readonly Label settingsAccount = new Label();

	private readonly UsageBar meter = new UsageBar();

	private readonly LoadingTrack loadingBar = new LoadingTrack();

	private readonly Label loadingMessage = new Label();

	private readonly TableLayoutPanel loadingBanner;

	private readonly NotifyIcon tray = new NotifyIcon();

	private readonly Button add;

	private readonly Button rename;

	private readonly Button diskRename;

	private readonly Button shareFile;

	private readonly Button folderIcons;

	private readonly Button primary;

	private readonly Button own;

	private readonly Button actions;

	private readonly Button disconnect;

	private readonly Button detachAll;

	private readonly Button recycleBin;

	private readonly Button settingsDetachAll;

	private bool findingRecycleBin;

	private readonly ToolStripMenuItem update;

	private readonly HashSet<string> quotaRequests = new HashSet<string>();

	private readonly HashSet<string> temporaryQuotaRequests = new HashSet<string>();

	private readonly TableLayoutPanel dashboard;

	private readonly TableLayoutPanel settings;

	private readonly TableLayoutPanel space;

	private readonly TableLayoutPanel accountRow;

	private readonly List<CloudProfile> profiles;

	private readonly Dictionary<string, CloudMount> mounts = new Dictionary<string, CloudMount>();

	private readonly Dictionary<string, string> copyMessages = new Dictionary<string, string>();

	private CloudProfile copying;

	private CloudProfile connectingAccount;

	private string signingInProvider;

	private DateTime nextCopy;

	private bool busy;

	private bool loading;

	private bool exitRequested;

	private bool canClose;

	private bool upgradeRequested;

	private bool resizingWindow;

	private bool confirmingShare;

	private CloudProfile CopyAccount => copyAccount.SelectedItem as CloudProfile;

	private IEnumerable<CloudProfile> ActiveProfiles => profiles.Where((CloudProfile profile) => !profile.IsDuplicate);

	private bool KeepsRunning => copying != null || profiles.Any((CloudProfile account) => account.HasAutomaticCopies);

	private CloudProfile Selected => accounts.SelectedItem as CloudProfile;

	private void CreateOverview(TableLayoutPanel body)
	{
		pageBody = body;
		overview = AppLayout.Stack();
		TableLayoutPanel tableLayoutPanel = AppLayout.Stack();
		AppLayout.Row(tableLayoutPanel, CompactText("Debesies diskai", new Font("Segoe UI", 21f, FontStyle.Bold), AppLayout.DeepWine));
		AppLayout.ConfigureMessage(driveCount, "Prijungtų diskų skaičius");
		driveCount.ForeColor = AppLayout.Muted;
		AppLayout.Row(tableLayoutPanel, driveCount);
		TableLayoutPanel tableLayoutPanel2 = AppLayout.Stack(2);
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		overviewAdd = SurfaceAction("+ Paskyra", delegate
		{
			add.ContextMenuStrip.Show(overviewAdd, new Point(0, overviewAdd.Height));
		});
		overviewAdd.Dock = DockStyle.None;
		overviewAdd.Anchor = AnchorStyles.Right;
		AppLayout.Primary(overviewAdd);
		overviewDetachAll = SurfaceAction("Atjungti visus", DetachAll);
		TableLayoutPanel tableLayoutPanel3 = AppLayout.Stack(2);
		tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		AppLayout.Row(tableLayoutPanel3, overviewAdd, overviewDetachAll);
		AppLayout.Row(tableLayoutPanel2, tableLayoutPanel, tableLayoutPanel3);
		AppLayout.Row(overview, tableLayoutPanel2);
		Button button = SurfaceAction("← Diskų kortelės", delegate
		{
			ShowOverviewDetails(details: false);
		});
		button.Dock = DockStyle.None;
		button.Anchor = AnchorStyles.Left;
		AppLayout.Row(overview, button);
		CreateOverviewDisks();
		AppLayout.Row(body, overview);
		CreateCardOverview(body);
		body.Parent.SizeChanged += delegate
		{
			QueueOverviewLayout();
		};
		activityPage = AppLayout.Stack();
		AppLayout.Row(activityPage, AppLayout.PageTitle("Veikla", "Šios sesijos diskų, kopijų ir ryšio pranešimai."));
		TableLayoutPanel tableLayoutPanel4 = AppLayout.Card();
		AppLayout.ConfigureMessage(activityText, "Šios sesijos veikla");
		AppLayout.Row(tableLayoutPanel4, activityText);
		AppLayout.Row(activityPage, tableLayoutPanel4);
		AppLayout.Row(body, activityPage);
		CreateSidebar();
	}

	private void CreateSidebar()
	{
		TableLayoutPanel sidebar = AppLayout.Stack();
		sidebar.AutoSize = false;
		sidebar.Dock = DockStyle.Left;
		sidebar.BackColor = Color.White;
		sidebar.Padding = new Padding(12, 12, 12, 10);
		TableLayoutPanel tableLayoutPanel = AppLayout.Stack(2);
		tableLayoutPanel.Margin = new Padding(0, 0, 0, 10);
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		Bitmap logo = base.Icon.ToBitmap();
		PictureBox pictureBox = new PictureBox();
		pictureBox.Image = logo;
		pictureBox.Size = new Size(29, 29);
		pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
		pictureBox.Anchor = AnchorStyles.Left;
		PictureBox pictureBox2 = pictureBox;
		pictureBox2.Disposed += delegate
		{
			logo.Dispose();
		};
		AppLayout.Row(tableLayoutPanel, pictureBox2, CompactText("KJJG", new Font("Segoe UI", 13f, FontStyle.Bold), AppLayout.Wine));
		AppLayout.Row(sidebar, tableLayoutPanel);
		string[] array = new string[5] { "Apžvalga", "Diskai", "Kopijos", "Veikla", "Nustatymai" };
		for (int num = 0; num < array.Length; num++)
		{
			int index = num;
			Button button = SurfaceAction(array[num], delegate
			{
				if (index == 0)
				{
					ShowOverviewDetails(details: false);
				}
				else
				{
					ShowPage(index);
				}
			});
			button.TextAlign = ContentAlignment.MiddleLeft;
			button.Padding = new Padding(10, 4, 8, 4);
			button.FlatAppearance.BorderSize = 0;
			button.FlatAppearance.MouseOverBackColor = CardHover;
			button.FlatAppearance.MouseDownBackColor = AppLayout.RoseTint;
			button.Paint += delegate(object sender, PaintEventArgs e)
			{
				if (index != currentPage)
				{
					return;
				}
				using Pen pen = new Pen(AppLayout.Wine, 2f);
				e.Graphics.DrawLine(pen, 1, 5, 1, button.Height - 5);
			};
			navigationButtons[num] = button;
			AppLayout.Row(sidebar, button);
		}
		AppLayout.Row(sidebar, new Panel
		{
			Dock = DockStyle.Fill,
			Margin = Padding.Empty
		});
		sidebar.RowStyles[sidebar.RowCount - 1] = new RowStyle(SizeType.Percent, 100f);
		AppLayout.Row(sidebar, CompactText("Kauno Jono Jablonskio\ngimnazija", new Font("Segoe UI", 8.5f), CardMuted));
		Label version = CompactText("Versija " + typeof(MultiCloudWindow).Assembly.GetName().Version.ToString(3), new Font("Segoe UI", 8.5f), CardMuted);
		AppLayout.Row(sidebar, version);
		layoutNavigation = delegate
		{
			int val = navigationButtons.Max((Button button3) => button3.GetPreferredSize(Size.Empty).Width + button3.Margin.Horizontal);
			sidebar.Width = sidebar.Padding.Horizontal + Math.Max(146, Math.Max(val, version.GetPreferredSize(Size.Empty).Width + version.Margin.Horizontal));
		};
		base.Shown += delegate
		{
			QueueNavigationLayout();
		};
		Button[] array2 = navigationButtons;
		foreach (Button button2 in array2)
		{
			button2.FontChanged += delegate
			{
				QueueNavigationLayout();
			};
		}
		layoutNavigation();
		base.Controls.Add(sidebar);
	}

	private void QueueNavigationLayout()
	{
		if (resizingWindow || !base.IsHandleCreated || base.IsDisposed || navigationLayoutQueued)
		{
			return;
		}
		navigationLayoutQueued = true;
		BeginInvoke((Action)delegate
		{
			navigationLayoutQueued = false;
			if (!resizingWindow && !base.IsDisposed)
			{
				layoutNavigation();
			}
		});
	}

	private void QueueOverviewLayout()
	{
		if (resizingWindow || !base.IsHandleCreated || base.IsDisposed || overviewResizeQueued || (!pendingOverviewRefresh && overviewLayoutWidth == pageBody.Parent.Width))
		{
			return;
		}
		overviewResizeQueued = true;
		BeginInvoke((Action)delegate
		{
			overviewResizeQueued = false;
			if (!resizingWindow && !base.IsDisposed && (pendingOverviewRefresh || overviewLayoutWidth != pageBody.Parent.Width))
			{
				RenderOverview();
			}
		});
	}

	private static Label CompactText(string text, Font font = null, Color? color = null)
	{
		Label label = AppLayout.Text(text, font, color);
		label.BackColor = Color.Transparent;
		label.Margin = new Padding(3, 2, 3, 2);
		return label;
	}

	private void ShowPage(int index)
	{
		pageBody.SuspendLayout();
		try
		{
			bool visible = index == 0 && !showDiskDetails;
			overview.Visible = index == 0 && showDiskDetails;
			cardOverview.Visible = visible;
			dashboard.Visible = index == 1;
			copiesPage.Visible = index == 2;
			settings.Visible = index == 4;
			activityPage.Visible = index == 3;
			currentPage = index;
			TableLayoutPanel tableLayoutPanel = pageBody;
			Color backColor = (pageBody.Parent.BackColor = CardCanvas);
			tableLayoutPanel.BackColor = backColor;
			for (int i = 0; i < navigationButtons.Length; i++)
			{
				navigationButtons[i].BackColor = ((i == index) ? CardHover : Color.White);
				navigationButtons[i].ForeColor = ((i == index) ? AppLayout.DeepWine : CardText);
				navigationButtons[i].Invalidate();
			}
			((Panel)pageBody.Parent).AutoScrollPosition = Point.Empty;
			if (index == 0)
			{
				RenderOverview();
			}
			if (index == 2)
			{
				RefreshCopyPage();
			}
			if (index == 3)
			{
				RefreshActivity();
			}
		}
		finally
		{
			pageBody.ResumeLayout(performLayout: true);
		}
	}

	private void RecordActivity(string message)
	{
		string text = DateTime.Now.ToString("HH:mm") + "  ·  " + message;
		if (activityEntries.Count <= 0 || !(activityEntries[0] == text))
		{
			activityEntries.Insert(0, text);
			if (activityEntries.Count > 16)
			{
				activityEntries.RemoveAt(activityEntries.Count - 1);
			}
			if (activityPage.Visible)
			{
				RefreshActivity();
			}
		}
	}

	private void RefreshActivity()
	{
		activityText.Text = ((activityEntries.Count == 0) ? "Šioje sesijoje pranešimų dar nėra." : string.Join(Environment.NewLine + Environment.NewLine, activityEntries));
	}

	private void CreateOverviewDisks()
	{
		overviewSplit = AppLayout.Stack(2);
		overviewDisks = new ListBox
		{
			AccessibleName = "Apžvalgos diskai",
			Dock = DockStyle.Top,
			DrawMode = DrawMode.OwnerDrawFixed,
			IntegralHeight = false,
			BorderStyle = BorderStyle.None,
			BackColor = Color.White,
			Margin = Padding.Empty
		};
		overviewDisks.DrawItem += DrawOverviewDisk;
		overviewDisks.FontChanged += delegate
		{
			SizeOverviewList();
		};
		overviewDisks.SelectedIndexChanged += delegate
		{
			if (!updatingOverviewSelection && overviewDisks.SelectedItem is CloudProfile)
			{
				accounts.SelectedItem = overviewDisks.SelectedItem;
			}
		};
		overviewDetails = AppLayout.Card();
		overviewDetails.Padding = new Padding(16, 13, 16, 14);
		detailName = CompactText("", new Font("Segoe UI", 17f, FontStyle.Bold), AppLayout.DeepWine);
		detailIdentity = CompactText("", null, AppLayout.Muted);
		detailStatus = CompactText("");
		detailCapacity = CompactText("", new Font("Segoe UI", 14f, FontStyle.Bold), AppLayout.Ink);
		detailCopies = CompactText("", null, AppLayout.Muted);
		detailBar = new UsageBar
		{
			Dock = DockStyle.Fill,
			Height = 6,
			AccessibleName = "Užimtos debesies vietos procentai",
			TrackColor = AppLayout.RoseTint,
			FillColor = AppLayout.Wine
		};
		FlowLayoutPanel tools = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			WrapContents = true,
			Dock = DockStyle.Fill,
			Margin = new Padding(0, 7, 0, 0)
		};
		detailOpen = SurfaceAction("Atverti diską", delegate
		{
			if (Selected != null)
			{
				if (mounts.ContainsKey(Selected.Key))
				{
					OpenSelected(personal: false);
				}
				else
				{
					AttachSelected();
				}
			}
		});
		AppLayout.Primary(detailOpen);
		detailRecycleBin = SurfaceAction("Šiukšlinė", OpenRecycleBin);
		detailRecycleBin.AccessibleName = "OneDrive šiukšlinė naršyklėje";
		detailDetach = SurfaceAction("Atjungti", DetachSelected);
		detailDetach.AccessibleName = "Atjungti pasirinktą diską";
		detailManageCopies = SurfaceAction("Tvarkyti kopijas", delegate
		{
			ShowPage(2);
			SelectCopyAccount(Selected);
		});
		detailRefresh = SurfaceAction("Atnaujinti talpą", RefreshSelected);
		Button[] array = new Button[5] { detailOpen, detailRecycleBin, detailDetach, detailManageCopies, detailRefresh };
		foreach (Button button in array)
		{
			button.Dock = DockStyle.None;
			button.Font = new Font("Segoe UI", 9.5f);
			button.Padding = new Padding(7, 4, 7, 4);
			tools.Controls.Add(button);
		}
		Action limitTools = delegate
		{
			tools.MaximumSize = new Size(Math.Max(1, overviewDetails.ClientSize.Width - overviewDetails.Padding.Horizontal), 0);
		};
		overviewDetails.ClientSizeChanged += delegate
		{
			limitTools();
		};
		limitTools();
		TableLayoutPanel tableLayoutPanel = AppLayout.Stack(2);
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		AppLayout.Row(tableLayoutPanel, detailIdentity, detailStatus);
		AppLayout.Row(overviewDetails, detailName);
		AppLayout.Row(overviewDetails, tableLayoutPanel);
		AppLayout.Row(overviewDetails, detailCapacity);
		AppLayout.Row(overviewDetails, detailBar);
		AppLayout.Row(overviewDetails, detailCopies);
		AppLayout.Row(overviewDetails, tools);
		ArrangeOverviewDisks(wide: true);
		AppLayout.Row(overview, overviewSplit);
		emptyOverview = AppLayout.Card();
		AppLayout.Row(emptyOverview, CompactText("Pridėkite debesies paskyrą", new Font("Segoe UI", 15f, FontStyle.Bold)));
		AppLayout.Row(emptyOverview, CompactText("Per „+ Paskyra“ galite prijungti „OneDrive“ arba „Google Drive“.", null, AppLayout.Muted));
		AppLayout.Row(overview, emptyOverview);
	}

	private void ArrangeOverviewDisks(bool wide)
	{
		overviewSplit.SuspendLayout();
		try
		{
			overviewSplit.Controls.Clear();
			overviewSplit.ColumnStyles.Clear();
			overviewSplit.RowStyles.Clear();
			overviewSplit.ColumnCount = ((!wide) ? 1 : 2);
			overviewSplit.RowCount = (wide ? 1 : 2);
			overviewSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, wide ? 36 : 100));
			if (wide)
			{
				overviewSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64f));
			}
			for (int i = 0; i < overviewSplit.RowCount; i++)
			{
				overviewSplit.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			}
			overviewDetails.Margin = new Padding(wide ? 12 : 0, (!wide) ? 10 : 0, 0, 0);
			overviewSplit.Controls.Add(overviewDisks, 0, 0);
			overviewSplit.Controls.Add(overviewDetails, wide ? 1 : 0, (!wide) ? 1 : 0);
			wideOverview = wide;
		}
		finally
		{
			overviewSplit.ResumeLayout(performLayout: true);
		}
	}

	private void SizeOverviewList()
	{
		int num = Math.Max(54, overviewDisks.Font.Height * 2 + 14);
		if (overviewDisks.ItemHeight != num)
		{
			overviewDisks.ItemHeight = num;
		}
		int num2 = Math.Min(wideOverview ? 6 : 4, Math.Max(1, overviewDisks.Items.Count)) * num;
		if (overviewDisks.Height != num2)
		{
			overviewDisks.Height = num2;
		}
	}

	private void DrawOverviewDisk(object sender, DrawItemEventArgs e)
	{
		if (e.Index < 0 || e.Index >= overviewDisks.Items.Count)
		{
			return;
		}
		CloudProfile cloudProfile = (CloudProfile)overviewDisks.Items[e.Index];
		bool flag = (e.State & DrawItemState.Selected) != 0;
		bool flag2 = mounts.ContainsKey(cloudProfile.Key);
		Rectangle bounds = e.Bounds;
		Font font = overviewDisks.Font;
		using (SolidBrush brush = new SolidBrush(flag ? AppLayout.RoseTint : Color.White))
		{
			using SolidBrush brush2 = new SolidBrush(flag ? AppLayout.Wine : Color.FromArgb(248, 238, 242));
			using Pen pen = new Pen(AppLayout.Border);
			e.Graphics.FillRectangle(brush, bounds);
			e.Graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
			int num = Math.Max(36, font.Height * 2);
			int num2 = font.Height + 9;
			Rectangle rectangle = new Rectangle(bounds.Left + 10, bounds.Top + (bounds.Height - num2) / 2, num, num2);
			e.Graphics.FillRectangle(brush2, rectangle);
			TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
			TextRenderer.DrawText(e.Graphics, Drive.ValidLetter(cloudProfile.Letter) ? cloudProfile.Letter : "—", font, rectangle, flag ? Color.White : AppLayout.DeepWine, flags);
			int num3 = rectangle.Right + 10;
			int num4 = Math.Max(1, bounds.Right - num3 - 7);
			TextFormatFlags flags2 = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
			int num5 = bounds.Top + Math.Max(2, (bounds.Height - font.Height * 2) / 2);
			TextRenderer.DrawText(e.Graphics, cloudProfile.Name, font, new Rectangle(num3, num5, num4, font.Height), AppLayout.Ink, flags2);
			string text = ((cloudProfile == connectingAccount) ? "Jungiamasi…" : (flag2 ? "Prijungta" : "Neprijungta"));
			string text2 = ProviderName(cloudProfile) + " · " + text;
			TextFormatFlags flags3 = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
			if (TextRenderer.MeasureText(e.Graphics, text2, font, new Size(2000, font.Height), flags3).Width + 8 > num4)
			{
				text2 = text;
			}
			TextRenderer.DrawText(e.Graphics, text2, font, new Rectangle(num3, num5 + font.Height, num4, font.Height), flag2 ? Color.FromArgb(16, 95, 67) : AppLayout.Muted, flags2);
		}
		e.DrawFocusRectangle();
	}

	private static string ProviderName(CloudProfile account)
	{
		return (account.Provider == "drive") ? "Google Drive" : "OneDrive";
	}

	private void RenderOverview()
	{
		if (profiles == null)
		{
			return;
		}
		if (resizingWindow)
		{
			pendingOverviewRefresh = true;
			return;
		}
		pendingOverviewRefresh = false;
		overviewLayoutWidth = pageBody.Parent.Width;
		if (cardOverview.Visible)
		{
			RenderCardOverview();
		}
		else
		{
			if (!overview.Visible)
			{
				return;
			}
			CloudProfile[] array = ActiveProfiles.ToArray();
			bool flag = overviewLayoutWidth >= Math.Max(650, overviewDisks.Font.Height * 24);
			if (flag != wideOverview || overviewSplit.Controls.Count == 0)
			{
				ArrangeOverviewDisks(flag);
			}
			updatingOverviewSelection = true;
			try
			{
				if (!overviewDisks.Items.Cast<CloudProfile>().SequenceEqual(array))
				{
					overviewDisks.BeginUpdate();
					try
					{
						overviewDisks.Items.Clear();
						overviewDisks.Items.AddRange(array);
					}
					finally
					{
						overviewDisks.EndUpdate();
					}
				}
				if (!object.ReferenceEquals(overviewDisks.SelectedItem, Selected))
				{
					overviewDisks.SelectedItem = Selected;
				}
				SizeOverviewList();
			}
			finally
			{
				updatingOverviewSelection = false;
			}
			overviewDisks.Enabled = !busy;
			overviewDisks.Invalidate();
			overviewAdd.Enabled = !busy && File.Exists(CloudMount.Engine);
			overviewDetachAll.Enabled = !busy && mounts.Count > 0;
			driveCount.Text = ((mounts.Count == 1) ? "Prijungtas 1 diskas" : ("Prijungta diskų · " + mounts.Count));
			emptyOverview.Visible = array.Length == 0;
			overviewSplit.Visible = array.Length != 0;
			CloudProfile selected = Selected;
			if (selected != null)
			{
				bool flag2 = mounts.ContainsKey(selected.Key);
				detailName.Text = selected.Name;
				detailIdentity.Text = (Drive.ValidLetter(selected.Letter) ? (selected.Letter + " · ") : "") + ProviderName(selected);
				detailStatus.Text = ((selected == connectingAccount) ? "Jungiamasi…" : (flag2 ? "● Prijungta" : "○ Neprijungta"));
				detailStatus.ForeColor = (flag2 ? Color.FromArgb(16, 95, 67) : AppLayout.Muted);
				long[] value;
				bool flag3 = overviewQuotas.TryGetValue(selected.Key, out value);
				bool flag4 = flag3 && value[0] > 0;
				CultureInfo cultureInfo = CultureInfo.GetCultureInfo("lt-LT");
				detailCapacity.Text = (flag4 ? ("Laisva " + ((double)value[1] / 1073741824.0).ToString("N1", cultureInfo) + " GB iš " + ((double)value[0] / 1073741824.0).ToString("N1", cultureInfo) + " GB") : (flag3 ? ("Užimta " + ((double)value[2] / 1073741824.0).ToString("N1", cultureInfo) + " GB") : (quotaRequests.Contains(selected.Key) ? "Tikrinama talpa…" : "Talpa dar nenuskaityta")));
				detailBar.Visible = flag4;
				if (flag4)
				{
					detailBar.Value = (int)Math.Round(100.0 - 100.0 * (double)value[1] / (double)value[0]);
				}
				detailCopies.Text = ((copying == selected) ? "Vykdoma kopijavimo patikra…" : ((selected.HasAutomaticCopies && copyMessages.TryGetValue(selected.Key, out var value2)) ? value2 : (selected.HasAutomaticCopies ? ("Kopijuojami šaltiniai · " + selected.CopyRules.Count) : ((selected.CopyRules.Count > 0) ? "Kopijos pristabdytos" : "Aplankų kopijos išjungtos"))));
				detailOpen.Text = (flag2 ? "Atverti diską" : "Prijungti diską");
				detailOpen.Enabled = primary.Enabled;
				detailDetach.Visible = flag2;
				detailDetach.Enabled = disconnect.Enabled;
				detailRecycleBin.Visible = selected.Provider == "onedrive";
				detailRecycleBin.Enabled = !busy && !findingRecycleBin;
				detailRefresh.Visible = !flag3;
				detailRefresh.Enabled = update.Enabled && File.Exists(CloudMount.Engine);
			}
		}
	}

	private void CreateCardOverview(TableLayoutPanel body)
	{
		cardOverview = AppLayout.Stack();
		cardOverview.BackColor = CardCanvas;
		cardHeader = AppLayout.Stack(2);
		cardHeader.BackColor = Color.Transparent;
		cardHeading = AppLayout.Stack();
		cardHeading.BackColor = Color.Transparent;
		cardHeading.Margin = Padding.Empty;
		cardCount = CompactText("", null, CardMuted);
		AppLayout.Row(cardHeading, CompactText("Debesies diskai", new Font("Segoe UI", 22f, FontStyle.Bold), CardText));
		AppLayout.Row(cardHeading, cardCount);
		cardActions = new FlowLayoutPanel
		{
			Dock = DockStyle.Top,
			BackColor = Color.Transparent,
			WrapContents = true,
			Margin = Padding.Empty
		};
		cardAdd = CardAction("+ Paskyra", delegate
		{
			add.ContextMenuStrip.Show(cardAdd, new Point(0, cardAdd.Height));
		}, primary: true);
		cardDetachAll = CardAction("Atjungti visus", DetachAll);
		cardDetails = CardAction("Diskų sąrašas", delegate
		{
			ShowOverviewDetails(details: true);
		});
		cardDetails.AccessibleName = "Atverti diskų sąrašą ir pasirinkto disko informaciją";
		Button[] array = new Button[3] { cardDetails, cardDetachAll, cardAdd };
		foreach (Button button in array)
		{
			button.Dock = DockStyle.None;
			cardActions.Controls.Add(button);
		}
		AppLayout.Row(cardOverview, cardHeader);
		LayoutCardHeader(base.ClientSize.Width);
		cardSummary = CardSurface(2);
		cardSummary.AutoSize = false;
		cardSummary.Dock = DockStyle.Top;
		cardSummary.Padding = new Padding(16, 7, 16, 7);
		cardSummaryValue = AppLayout.Stack();
		cardSummaryValue.BackColor = Color.Transparent;
		cardSummaryValue.Margin = Padding.Empty;
		cardSummaryGraph = AppLayout.Stack();
		cardSummaryGraph.BackColor = Color.Transparent;
		cardSummaryGraph.Margin = Padding.Empty;
		cardSummaryGraph.Padding = new Padding(8, 5, 0, 0);
		cardFree = CompactText("", new Font("Segoe UI", 18f, FontStyle.Bold), AppLayout.Wine);
		cardFree.AccessibleName = "Bendra laisva vieta prijungtuose diskuose";
		cardCapacityNote = CompactText("", null, CardMuted);
		cardCapacityBar = new CapacityGraphic
		{
			Dock = DockStyle.Fill,
			Height = 10,
			Margin = new Padding(3, 5, 3, 5),
			AccessibleName = "Bendra užimta ir laisva vieta"
		};
		cardCapacityTitle = CompactText("IŠ VISO LAISVA", new Font("Segoe UI", 8.5f, FontStyle.Bold), CardMuted);
		AppLayout.Row(cardSummaryValue, cardCapacityTitle);
		AppLayout.Row(cardSummaryValue, cardFree);
		AppLayout.Row(cardSummaryGraph, cardCapacityBar);
		cardSummaryGraph.RowStyles[0] = new RowStyle(SizeType.Absolute, 20f);
		AppLayout.Row(cardSummaryGraph, cardCapacityNote);
		ArrangeCardSummary(wide: true);
		AppLayout.Row(cardOverview, cardSummary);
		cardGrid = new DashboardGrid();
		cardGrid.BackColor = Color.Transparent;
		AppLayout.Row(cardOverview, cardGrid);
		AppLayout.Row(body, cardOverview);
	}

	private void ArrangeCardSummary(bool wide)
	{
		cardSummary.SuspendLayout();
		try
		{
			cardSummary.Controls.Clear();
			cardSummary.ColumnStyles.Clear();
			cardSummary.RowStyles.Clear();
			cardSummary.ColumnCount = ((!wide) ? 1 : 2);
			cardSummary.RowCount = (wide ? 1 : 2);
			cardSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, wide ? 33 : 100));
			if (wide)
			{
				cardSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67f));
			}
			for (int i = 0; i < cardSummary.RowCount; i++)
			{
				cardSummary.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			}
			cardSummary.Controls.Add(cardSummaryValue, 0, 0);
			cardSummary.Controls.Add(cardSummaryGraph, wide ? 1 : 0, (!wide) ? 1 : 0);
			cardSummaryWide = wide;
		}
		finally
		{
			cardSummary.ResumeLayout(performLayout: true);
		}
	}

	private void ShowOverviewDetails(bool details)
	{
		showDiskDetails = details;
		ShowPage(0);
	}

	private void LayoutCardHeader(int width)
	{
		int num = cardActions.Controls.Cast<Button>().Sum((Button button) => button.GetPreferredSize(Size.Empty).Width + button.Margin.Horizontal);
		bool flag = width >= num + cardHeading.Controls[0].GetPreferredSize(Size.Empty).Width + 18;
		int num2 = Math.Max(1, flag ? num : width);
		cardHeader.SuspendLayout();
		try
		{
			cardActions.Width = num2;
			cardActions.Height = cardActions.GetPreferredSize(new Size(num2, 0)).Height;
			if (flag == cardHeaderWide && cardHeader.Controls.Count != 0)
			{
				if (flag && cardHeader.ColumnStyles[1].Width != (float)num)
				{
					cardHeader.ColumnStyles[1].Width = num;
				}
				return;
			}
			cardHeaderWide = flag;
			cardHeader.Controls.Clear();
			cardHeader.ColumnStyles.Clear();
			cardHeader.RowStyles.Clear();
			cardHeader.ColumnCount = ((!flag) ? 1 : 2);
			cardHeader.RowCount = (flag ? 1 : 2);
			cardHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
			if (flag)
			{
				cardHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, num));
			}
			for (int num3 = 0; num3 < cardHeader.RowCount; num3++)
			{
				cardHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			}
			cardHeader.Controls.Add(cardHeading, 0, 0);
			cardHeader.Controls.Add(cardActions, flag ? 1 : 0, (!flag) ? 1 : 0);
		}
		finally
		{
			cardHeader.ResumeLayout(performLayout: true);
		}
	}

	private static Button CardAction(string label, Action click, bool primary = false)
	{
		Button button = SurfaceAction(label, click);
		button.FlatAppearance.BorderColor = CardTrack;
		button.FlatAppearance.MouseOverBackColor = CardHover;
		button.BackColor = CardPanel;
		button.ForeColor = AppLayout.DeepWine;
		if (primary)
		{
			AppLayout.Primary(button);
		}
		return button;
	}

	private static TableLayoutPanel CardSurface(int columns)
	{
		RoundedDashboardPanel roundedDashboardPanel = new RoundedDashboardPanel();
		roundedDashboardPanel.ColumnCount = columns;
		roundedDashboardPanel.RowCount = 0;
		roundedDashboardPanel.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
		roundedDashboardPanel.AutoSize = true;
		roundedDashboardPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		roundedDashboardPanel.Dock = DockStyle.Fill;
		roundedDashboardPanel.Padding = new Padding(12, 9, 12, 10);
		roundedDashboardPanel.Margin = new Padding(0, 0, 0, 9);
		roundedDashboardPanel.BackColor = CardPanel;
		RoundedDashboardPanel roundedDashboardPanel2 = roundedDashboardPanel;
		if (columns == 1)
		{
			roundedDashboardPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		}
		return roundedDashboardPanel2;
	}

	private void RenderCardOverview()
	{
		CloudProfile[] array = ActiveProfiles.ToArray();
		int num = overviewLayoutWidth;
		int num2 = Math.Max(1, num - pageBody.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
		LayoutCardHeader(num2);
		bool flag = num >= Math.Max(575, cardOverview.Font.Height * 22);
		if (flag != cardSummaryWide)
		{
			ArrangeCardSummary(flag);
		}
		int columns = Math.Min(3, Math.Max(1, (num - 37) / Math.Max(235, cardOverview.Font.Height * 9)));
		if (!dashboardCards.Select((DashboardCard card) => card.Account).SequenceEqual(array))
		{
			cardGrid.SuspendLayout();
			try
			{
				foreach (DashboardCard dashboardCard in dashboardCards)
				{
					dashboardCard.Panel.Dispose();
				}
				dashboardCards.Clear();
				CloudProfile[] array2 = array;
				foreach (CloudProfile account in array2)
				{
					DashboardCard current = CreateDashboardCard(account);
					dashboardCards.Add(current);
					cardGrid.Controls.Add(current.Panel);
				}
			}
			finally
			{
				cardGrid.ResumeLayout(performLayout: false);
			}
		}
		double num4 = 0.0;
		double num5 = 0.0;
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		foreach (DashboardCard dashboardCard2 in dashboardCards)
		{
			CloudProfile account = dashboardCard2.Account;
			bool flag2 = mounts.ContainsKey(account.Key);
			long[] value;
			bool flag3 = overviewQuotas.TryGetValue(account.Key, out value) && value[0] > 0 && value[1] >= 0 && value[1] <= value[0];
			bool flag4 = flag2 && flag3 && ((double)value[1] <= 5368709120.0 || (double)value[1] <= (double)value[0] * 0.1);
			if (flag2)
			{
				num6++;
				if (flag4)
				{
					num8++;
				}
				if (flag3)
				{
					num7++;
					num5 += (double)value[0];
					num4 += (double)value[1];
				}
			}
			RefreshDashboardCard(dashboardCard2, flag2, flag3 ? value : null, flag4);
		}
		LayoutDashboardCards(num2, columns);
		cardCount.Text = "Prijungta diskų: " + num6 + ((num8 > 0) ? ("  ·  Mažai vietos: " + num8) : "");
		cardFree.Text = ((num7 > 0) ? FormatDashboardCapacity(num4) : "—");
		cardCapacityBar.Visible = num7 > 0;
		cardSummaryGraph.RowStyles[0].Height = ((num7 > 0) ? 20 : 0);
		cardCapacityBar.SetCapacity(num4, num5);
		cardCapacityNote.Text = ((num6 == 0) ? "Prijunkite diską, kad matytumėte bendrą talpą." : ((num7 == 0) ? "Laukiama diskų talpos duomenų." : ("Užimta " + FormatDashboardCapacity(Math.Max(0.0, num5 - num4)) + " iš " + FormatDashboardCapacity(num5) + ((num7 < num6) ? (" · Talpa gauta iš " + num7 + " iš " + num6 + " diskų") : ""))));
		int num9 = Math.Max(1, num2 - cardSummary.Padding.Horizontal);
		int num10 = (flag ? (num9 / 3) : num9);
		int num11 = (flag ? (num9 - num10) : num9);
		int num12 = SummaryLabelHeight(cardCapacityTitle, num10) + SummaryLabelHeight(cardFree, num10);
		int num13 = cardSummaryGraph.Padding.Vertical + (cardCapacityBar.Visible ? 20 : 0) + SummaryLabelHeight(cardCapacityNote, num11 - cardSummaryGraph.Padding.Horizontal);
		cardSummary.Height = cardSummary.Padding.Vertical + (flag ? Math.Max(num12, num13) : (num12 + num13));
		cardAdd.Enabled = !busy && File.Exists(CloudMount.Engine);
		cardDetachAll.Enabled = !busy && num6 > 0;
		cardDetails.Enabled = array.Length > 0;
	}

	private static int SummaryLabelHeight(Label label, int width)
	{
		return label.Margin.Vertical + label.GetPreferredSize(new Size(Math.Max(1, width - label.Margin.Horizontal), 0)).Height;
	}

	private void LayoutDashboardCards(int width, int columns)
	{
		int num = 0;
		int num2 = Math.Max(columns, width - 9 * (columns - 1));
		cardGrid.SuspendLayout();
		try
		{
			for (int i = 0; i < dashboardCards.Count; i += columns)
			{
				int num3 = 0;
				int num4 = Math.Min(columns, dashboardCards.Count - i);
				for (int j = 0; j < num4; j++)
				{
					TableLayoutPanel panel = dashboardCards[i + j].Panel;
					int num5 = j * num2 / columns;
					int num6 = (j + 1) * num2 / columns - num5;
					int val = panel.GetPreferredSize(new Size(num6, 0)).Height;
					panel.SetBounds(num5 + 9 * j, num, num6, val);
					num3 = Math.Max(num3, val);
				}
				for (int j = 0; j < num4; j++)
				{
					dashboardCards[i + j].Panel.Height = num3;
				}
				num += num3 + 9;
			}
			cardGrid.Height = num;
		}
		finally
		{
			cardGrid.ResumeLayout(performLayout: false);
		}
	}

	private DashboardCard CreateDashboardCard(CloudProfile account)
	{
		DashboardCard dashboardCard = new DashboardCard();
		dashboardCard.Account = account;
		dashboardCard.Panel = CardSurface(1);
		DashboardCard dashboardCard2 = dashboardCard;
		dashboardCard2.Panel.AutoSize = false;
		dashboardCard2.Panel.Dock = DockStyle.None;
		dashboardCard2.Panel.Margin = Padding.Empty;
		Font small = new Font(Font.FontFamily, Math.Max(8f, cardOverview.Font.Size * 0.81f));
		dashboardCard2.Panel.Disposed += delegate
		{
			small.Dispose();
		};
		dashboardCard2.Identity = CompactText("", small, CardMuted);
		dashboardCard2.Status = CompactText("", small, CardMuted);
		dashboardCard2.Status.Padding = new Padding(6, 2, 6, 2);
		Font nameFont = new Font(Font.FontFamily, cardOverview.Font.Size + 1f, FontStyle.Bold);
		dashboardCard2.Panel.Disposed += delegate
		{
			nameFont.Dispose();
		};
		dashboardCard2.Name = CompactText(account.Name, nameFont, CardText);
		dashboardCard2.Capacity = CompactText("", small, CardText);
		dashboardCard2.Copies = CompactText("", small, CardMuted);
		int num = Math.Max(55, cardOverview.Font.Height * 2 + 12);
		dashboardCard2.Ring = new UsageRing
		{
			Size = new Size(num, num),
			Anchor = AnchorStyles.Left
		};
		TableLayoutPanel tableLayoutPanel = AppLayout.Stack(2);
		tableLayoutPanel.BackColor = Color.Transparent;
		tableLayoutPanel.Margin = Padding.Empty;
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		AppLayout.Row(tableLayoutPanel, dashboardCard2.Identity, dashboardCard2.Status);
		AppLayout.Row(dashboardCard2.Panel, tableLayoutPanel);
		TableLayoutPanel tableLayoutPanel2 = AppLayout.Stack(2);
		tableLayoutPanel2.BackColor = Color.Transparent;
		tableLayoutPanel2.Margin = new Padding(0, 3, 0, 4);
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		TableLayoutPanel tableLayoutPanel3 = AppLayout.Stack();
		tableLayoutPanel3.BackColor = Color.Transparent;
		tableLayoutPanel3.Margin = Padding.Empty;
		AppLayout.Row(tableLayoutPanel3, dashboardCard2.Name);
		AppLayout.Row(tableLayoutPanel3, dashboardCard2.Capacity);
		AppLayout.Row(tableLayoutPanel2, dashboardCard2.Ring, tableLayoutPanel3);
		AppLayout.Row(dashboardCard2.Panel, tableLayoutPanel2);
		AppLayout.Row(dashboardCard2.Panel, dashboardCard2.Copies);
		TableLayoutPanel tableLayoutPanel4 = AppLayout.Stack(2);
		tableLayoutPanel4.BackColor = Color.Transparent;
		tableLayoutPanel4.Margin = Padding.Empty;
		tableLayoutPanel4.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel4.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		dashboardCard2.Open = CardAction("Atverti diską", delegate
		{
			accounts.SelectedItem = account;
			if (mounts.ContainsKey(account.Key))
			{
				OpenSelected(personal: false);
			}
			else
			{
				AttachSelected();
			}
		}, primary: true);
		dashboardCard2.More = CardAction("···", delegate
		{
		});
		Button open = dashboardCard2.Open;
		Padding padding = (dashboardCard2.More.Padding = new Padding(8, 2, 8, 2));
		open.Padding = padding;
		dashboardCard2.More.AccessibleName = "Disko „" + account.Name + "“ veiksmai";
		Action select = delegate
		{
			accounts.SelectedItem = account;
		};
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Disko informacija", null, delegate
		{
			select();
			ShowOverviewDetails(details: true);
		});
		ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem("Pervadinti diską", null, delegate
		{
			select();
			Rename();
		});
		ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem("Tvarkyti kopijas", null, delegate
		{
			select();
			ShowPage(2);
			SelectCopyAccount(account);
		});
		ToolStripMenuItem trash = new ToolStripMenuItem("OneDrive šiukšlinė", null, delegate
		{
			select();
			OpenRecycleBin();
		});
		ToolStripMenuItem refresh = new ToolStripMenuItem("Atnaujinti talpą", null, delegate
		{
			select();
			RefreshSelected();
		});
		ToolStripMenuItem detach = new ToolStripMenuItem("Atjungti diską", null, delegate
		{
			select();
			DetachSelected();
		});
		AttachMenu(dashboardCard2.More, toolStripMenuItem, toolStripMenuItem2, toolStripMenuItem3, trash, refresh, detach);
		dashboardCard2.More.ContextMenuStrip.Opening += delegate
		{
			trash.Visible = account.Provider == "onedrive";
			trash.Enabled = !findingRecycleBin;
			refresh.Enabled = !quotaRequests.Contains(account.Key) && account != copying;
			detach.Enabled = mounts.ContainsKey(account.Key) && account != copying;
		};
		AppLayout.Row(tableLayoutPanel4, dashboardCard2.Open, dashboardCard2.More);
		AppLayout.Row(dashboardCard2.Panel, tableLayoutPanel4);
		return dashboardCard2;
	}

	private void RefreshDashboardCard(DashboardCard card, bool connected, long[] quotaBytes, bool low)
	{
		CloudProfile account = card.Account;
		bool flag = account == connectingAccount;
		bool flag2 = quotaRequests.Contains(account.Key);
		card.Name.Text = account.Name;
		card.Identity.Text = (Drive.ValidLetter(account.Letter) ? (account.Letter + " · ") : "") + ProviderName(account);
		card.Status.Text = (flag ? "Jungiamasi…" : (low ? "Mažai vietos" : (connected ? "Prijungta" : "Neprijungta")));
		card.Status.ForeColor = ((flag || low) ? AppLayout.DeepWine : CardMuted);
		card.Status.BackColor = ((flag || low) ? AppLayout.RoseTint : CardHover);
		card.Capacity.Text = ((quotaBytes != null) ? ("Laisva " + FormatDashboardCapacity(quotaBytes[1]) + Environment.NewLine + "iš " + FormatDashboardCapacity(quotaBytes[0])) : (flag ? "" : (flag2 ? "Tikrinama talpa…" : "Talpa dar nenuskaityta")));
		card.Ring.SetUsage((quotaBytes != null) ? new double?(Math.Round((1.0 - (double)quotaBytes[1] / (double)quotaBytes[0]) * 100.0, 1)) : ((double?)null), AppLayout.Wine, flag ? "Jungiamasi…" : (flag2 ? "Tikrinama talpa…" : null));
		card.Copies.Text = ((copying == account) ? "Vykdomos kopijos…" : ((account.HasAutomaticCopies && copyMessages.TryGetValue(account.Key, out var value)) ? value : (account.HasAutomaticCopies ? ("Kopijuojami šaltiniai · " + account.CopyRules.Count) : ((account.CopyRules.Count > 0) ? "Kopijos pristabdytos" : "Kopijos išjungtos"))));
		card.Open.Text = (connected ? "Atverti diską" : "Prijungti");
		card.Open.Enabled = !busy && (connected || (File.Exists(CloudMount.Engine) && account != copying && !temporaryQuotaRequests.Contains(account.Key)));
		card.More.Enabled = !busy;
	}

	private void AnimateLoading()
	{
		if (resizingWindow)
		{
			return;
		}
		if (loadingBar.Visible)
		{
			loadingBar.Invalidate();
		}
		if (!cardOverview.Visible)
		{
			return;
		}
		foreach (DashboardCard dashboardCard in dashboardCards)
		{
			if (dashboardCard.Ring.IsLoading && dashboardCard.Ring.Visible)
			{
				dashboardCard.Ring.Invalidate();
			}
		}
	}

	private static string FormatDashboardCapacity(double bytes)
	{
		return (bytes / 1073741824.0).ToString("N1", CultureInfo.GetCultureInfo("lt-LT")) + " GB";
	}

	private void CreateCopiesPage(TableLayoutPanel body)
	{
		copiesPage = AppLayout.Stack();
		AppLayout.Row(copiesPage, AppLayout.PageTitle("Atsarginės kopijos", "Pasirinkti failai kopijuojami iš kompiuterio į debesį."));
		TableLayoutPanel tableLayoutPanel = AppLayout.Card();
		TableLayoutPanel tableLayoutPanel2 = AppLayout.Stack(2);
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		copyAccount.Dock = DockStyle.Fill;
		copyAccount.DropDownStyle = ComboBoxStyle.DropDownList;
		copyAccount.AccessibleName = "Atsarginių kopijų paskyra";
		copyAccount.SelectedIndexChanged += delegate
		{
			if (!updatingCopyAccount)
			{
				RefreshCopyPage();
			}
		};
		AppLayout.Row(tableLayoutPanel2, CompactText("Paskirtis"), copyAccount);
		AppLayout.Row(tableLayoutPanel, tableLayoutPanel2);
		AppLayout.ConfigureMessage(copyDestination, "Atsarginių kopijų vieta debesyje");
		copyDestination.ForeColor = AppLayout.Muted;
		AppLayout.Row(tableLayoutPanel, copyDestination);
		autoCopy.AutoSize = true;
		autoCopy.Text = "Automatiškai kopijuoti į debesį";
		AppLayout.Row(tableLayoutPanel, autoCopy);
		AppLayout.ConfigureMessage(copyInfo, "Sinchronizavimo būsena");
		copyInfo.ForeColor = AppLayout.Muted;
		AppLayout.Row(tableLayoutPanel, copyInfo);
		AppLayout.Row(copiesPage, tableLayoutPanel);
		TableLayoutPanel listCard = AppLayout.Card();
		AppLayout.Row(listCard, CompactText("Failai ir aplankai", new Font("Segoe UI", 13f, FontStyle.Bold)));
		FlowLayoutPanel tools = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			WrapContents = true,
			Dock = DockStyle.Fill,
			Margin = new Padding(0, 0, 0, 4)
		};
		addCopyFiles = SurfaceAction("+ Failai…", PickCopyFiles);
		addCopyFolder = SurfaceAction("+ Aplankas…", PickCopyFolder);
		removeCopySources = SurfaceAction("Pašalinti", RemoveCopies);
		removeCopySources.AccessibleName = "Pašalinti atrinktus kopijų šaltinius";
		Button[] array = new Button[3] { addCopyFiles, addCopyFolder, removeCopySources };
		foreach (Button button in array)
		{
			button.Dock = DockStyle.None;
			tools.Controls.Add(button);
		}
		Action limitTools = delegate
		{
			tools.MaximumSize = new Size(Math.Max(1, listCard.ClientSize.Width - listCard.Padding.Horizontal), 0);
		};
		listCard.ClientSizeChanged += delegate
		{
			limitTools();
		};
		limitTools();
		AppLayout.Row(listCard, tools);
		copyList.View = View.Details;
		copyList.FullRowSelect = true;
		copyList.ShowItemToolTips = true;
		copyList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
		copyList.HideSelection = false;
		copyList.Dock = DockStyle.Fill;
		copyList.Height = 172;
		copyList.BorderStyle = BorderStyle.None;
		copyList.AccessibleName = "Kopijuojami failai ir aplankai";
		copyList.Columns.Add("Šaltinis", 320);
		copyList.Columns.Add("Tipas", 95);
		copyList.Columns.Add("Būsena", 140);
		copyList.ClientSizeChanged += delegate
		{
			copyList.Columns[0].Width = Math.Max(105, copyList.ClientSize.Width - 248);
		};
		copyList.SelectedIndexChanged += delegate
		{
			removeCopySources.Enabled = !busy && copyList.SelectedItems.Count > 0;
		};
		AppLayout.ConfigureMessage(copyEmpty, "Kopijų sąrašo būsena");
		copyEmpty.ForeColor = AppLayout.Muted;
		AppLayout.Row(listCard, copyEmpty);
		AppLayout.Row(listCard, copyList);
		AppLayout.Row(copiesPage, listCard);
		AppLayout.Row(body, copiesPage);
	}

	private void SelectCopyAccount(CloudProfile account)
	{
		if (account != null)
		{
			RefreshCopyPage();
			copyAccount.SelectedItem = account;
		}
	}

	private void RefreshCopyPage()
	{
		if (profiles == null || !copiesPage.Visible)
		{
			return;
		}
		updatingCopyAccount = true;
		try
		{
			List<CloudProfile> list = ActiveProfiles.ToList();
			if (!copyAccount.Items.Cast<CloudProfile>().SequenceEqual(list))
			{
				CloudProfile selectedItem = CopyAccount ?? Selected;
				copyAccount.Items.Clear();
				foreach (CloudProfile item in list)
				{
					copyAccount.Items.Add(item);
				}
				copyAccount.SelectedItem = selectedItem;
				if (copyAccount.SelectedIndex < 0 && copyAccount.Items.Count > 0)
				{
					copyAccount.SelectedIndex = 0;
				}
			}
			CloudProfile cloudProfile = CopyAccount;
			List<FileCopyRule> list2 = ((cloudProfile == null) ? new List<FileCopyRule>() : cloudProfile.CopyRules);
			copyAccount.Enabled = !busy && list.Count > 0;
			copyDestination.Text = ((cloudProfile == null) ? "Pirmiausia pridėkite debesies paskyrą." : FileCopies.Destination(cloudProfile.Key));
			autoCopy.Enabled = !busy && cloudProfile != null && list2.Count > 0;
			autoCopy.Checked = cloudProfile?.HasAutomaticCopies ?? false;
			Button button = addCopyFiles;
			bool enabled = (addCopyFolder.Enabled = !busy && cloudProfile != null);
			button.Enabled = enabled;
			copyInfo.Text = ((cloudProfile == null) ? "" : ((copying != cloudProfile) ? ((cloudProfile.CopyEnabled && copyMessages.TryGetValue(cloudProfile.Key, out var value)) ? value : (cloudProfile.HasAutomaticCopies ? "Automatinis kopijavimas įjungtas" : "Automatinis kopijavimas pristabdytas")) : (cloudProfile.CopyEnabled ? "Tikrinami ir kopijuojami pakeitimai…" : "Baigiama vykstanti kopija.")));
			copyEmpty.Text = ((list2.Count == 0) ? "Sąrašas tuščias. Pridėkite failus arba aplanką." : "");
			copyEmpty.Visible = list2.Count == 0;
			copyList.Visible = list2.Count != 0;
			copyList.Height = Math.Min(190, 46 + list2.Count * Math.Max(24, copyList.Font.Height + 7));
			if (!(from ListViewItem row in copyList.Items
				select ((FileCopyRule)row.Tag).Key).SequenceEqual(list2.Select((FileCopyRule rule) => rule.Key)))
			{
				copyList.BeginUpdate();
				try
				{
					copyList.Items.Clear();
					foreach (FileCopyRule item2 in list2)
					{
						ListViewItem listViewItem = new ListViewItem(new string[3]
						{
							item2.Source,
							item2.Folder ? "Aplankas" : "Failas",
							""
						});
						listViewItem.Tag = item2;
						listViewItem.ToolTipText = item2.Source;
						ListViewItem value2 = listViewItem;
						copyList.Items.Add(value2);
					}
				}
				finally
				{
					copyList.EndUpdate();
				}
			}
			foreach (ListViewItem item3 in copyList.Items)
			{
				DateTime value3;
				string text = (copyTimes.TryGetValue(((FileCopyRule)item3.Tag).Key, out value3) ? ("Patikrinta " + value3.ToString("HH:mm")) : (cloudProfile.HasAutomaticCopies ? "Laukiama" : "Pristabdyta"));
				if (item3.SubItems[2].Text != text)
				{
					item3.SubItems[2].Text = text;
				}
			}
			removeCopySources.Enabled = !busy && copyList.SelectedItems.Count > 0;
		}
		finally
		{
			updatingCopyAccount = false;
		}
	}

	private void PickCopyFiles()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Multiselect = true;
		openFileDialog.CheckFileExists = true;
		using OpenFileDialog openFileDialog2 = openFileDialog;
		if (openFileDialog2.ShowDialog(this) == DialogResult.OK)
		{
			AddCopySources(openFileDialog2.FileNames, folder: false);
		}
	}

	private void PickCopyFolder()
	{
		FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.ShowNewFolderButton = false;
		using FolderBrowserDialog folderBrowserDialog2 = folderBrowserDialog;
		if (folderBrowserDialog2.ShowDialog(this) == DialogResult.OK)
		{
			AddCopySources(new string[1] { folderBrowserDialog2.SelectedPath }, folder: true);
		}
	}

	private async void AddCopySources(string[] paths, bool folder)
	{
		CloudProfile account = CopyAccount;
		if (busy || account == null)
		{
			return;
		}
		Begin();
		try
		{
			List<string> accepted = new List<string>();
			List<string> failed = new List<string>();
			await Task.Run(delegate
			{
				string[] array = paths;
				foreach (string text in array)
				{
					try
					{
						accepted.Add(FileCopies.LocalSource(text, folder));
					}
					catch (Exception error2)
					{
						failed.Add(Path.GetFileName(text) + " · " + Friendly(error2));
					}
				}
			});
			List<FileCopyRule> rules = new List<FileCopyRule>(account.CopyRules);
			foreach (string source in accepted)
			{
				if (!rules.Any((FileCopyRule rule) => string.Equals(rule.Source, source, StringComparison.OrdinalIgnoreCase)))
				{
					rules.Add(new FileCopyRule
					{
						Key = Guid.NewGuid().ToString("N"),
						Source = source,
						Folder = folder
					});
				}
			}
			if (rules.Count != account.CopyRules.Count)
			{
				SaveCopySources(account, rules);
			}
			if (failed.Count > 0)
			{
				Report(string.Join(Environment.NewLine, failed), error: true);
			}
		}
		catch (Exception error)
		{
			Report(Friendly(error), error: true);
		}
		finally
		{
			End();
		}
	}

	private void RemoveCopies()
	{
		CloudProfile cloudProfile = CopyAccount;
		if (busy || cloudProfile == null)
		{
			return;
		}
		HashSet<string> removed = new HashSet<string>(from ListViewItem row in copyList.SelectedItems
			select ((FileCopyRule)row.Tag).Key);
		if (removed.Count != 0)
		{
			SaveCopySources(cloudProfile, cloudProfile.CopyRules.Where((FileCopyRule rule) => !removed.Contains(rule.Key)).ToList());
		}
	}

	private void EditFolderIcons()
	{
		CloudProfile account = Selected;
		if (busy || account == null || account.Provider != "onedrive")
		{
			return;
		}
		string directory = account.Directory;
		Dictionary<string, string> choices = ((account.FolderIcons == null) ? new Dictionary<string, string>() : new Dictionary<string, string>(account.FolderIcons));
		Dictionary<string, byte[]> imports = new Dictionary<string, byte[]>();
		string[] symbols = ExplorerShortcuts.FolderNames.Keys.ToArray();
		Form dialog = new Form
		{
			Text = "OneDrive aplankų piktogramos",
			ClientSize = new Size(540, 550),
			MinimumSize = new Size(470, 400),
			BackColor = AppLayout.Canvas,
			ForeColor = AppLayout.Ink,
			Icon = base.Icon,
			Font = Font,
			AutoScaleMode = AutoScaleMode.Dpi,
			StartPosition = FormStartPosition.CenterParent,
			ShowInTaskbar = false,
			MaximizeBox = false,
			MinimizeBox = false
		};
		try
		{
			TableLayoutPanel table = AppLayout.Body(dialog);
			TableLayoutPanel tableLayoutPanel = AppLayout.Card();
			ComboBox folder = new ComboBox
			{
				Dock = DockStyle.Fill,
				DropDownStyle = ComboBoxStyle.DropDownList,
				AccessibleName = "Aplankas"
			};
			ComboBox theme = new ComboBox
			{
				Dock = DockStyle.Fill,
				DropDownStyle = ComboBoxStyle.DropDownList,
				AccessibleName = "Piktogramos išvaizda"
			};
			PictureBox preview = new PictureBox
			{
				Size = new Size(64, 64),
				SizeMode = PictureBoxSizeMode.Zoom,
				Anchor = AnchorStyles.None,
				AccessibleName = "Piktogramos peržiūra"
			};
			Label status = AppLayout.Text("", null, AppLayout.DeepWine);
			folder.Items.AddRange(symbols.Select((string symbol) => ExplorerShortcuts.FolderNames[symbol]).ToArray());
			bool updating = false;
			Button applyAll = null;
			Action refresh = delegate
			{
				if (folder.SelectedIndex < 0)
				{
					return;
				}
				string text = symbols[folder.SelectedIndex];
				choices.TryGetValue(text, out var value);
				imports.TryGetValue(text, out var value2);
				value = ExplorerShortcuts.ResolveChoice(directory, value);
				bool flag = value2 != null || value.StartsWith("custom-", StringComparison.Ordinal);
				updating = true;
				try
				{
					theme.Items.Clear();
					theme.Items.AddRange(ExplorerShortcuts.ThemeLabels);
					if (flag)
					{
						theme.Items.Add("Įkelta piktograma");
					}
					int num = Array.IndexOf(ExplorerShortcuts.ThemeNames, value);
					theme.SelectedItem = (flag ? "Įkelta piktograma" : ExplorerShortcuts.ThemeLabels[num]);
					applyAll.Enabled = !flag;
					Image image = preview.Image;
					preview.Image = null;
					image?.Dispose();
					preview.Image = ExplorerShortcuts.Preview(directory, text, value, value2);
					status.Text = "";
				}
				catch (Exception error)
				{
					status.Text = Friendly(error);
				}
				finally
				{
					updating = false;
				}
			};
			folder.SelectedIndexChanged += delegate
			{
				refresh();
			};
			theme.SelectedIndexChanged += delegate
			{
				if (!updating && theme.SelectedIndex >= 0 && !theme.SelectedItem.Equals("Įkelta piktograma"))
				{
					string key = symbols[folder.SelectedIndex];
					imports.Remove(key);
					choices[key] = ExplorerShortcuts.ThemeNames[theme.SelectedIndex];
					refresh();
				}
			};
			applyAll = SurfaceAction("Šį stilių taikyti visiems", delegate
			{
				if (theme.SelectedIndex >= 0 && theme.SelectedIndex < ExplorerShortcuts.ThemeNames.Length)
				{
					string value = ExplorerShortcuts.ThemeNames[theme.SelectedIndex];
					imports.Clear();
					string[] array = symbols;
					foreach (string key in array)
					{
						choices[key] = value;
					}
					refresh();
					status.Text = "Stilius parinktas visiems aplankams. Išsaugokite pakeitimus.";
				}
			});
			Button button = SurfaceAction("Pasirinkti savo .ico…", delegate
			{
				using OpenFileDialog openFileDialog = new OpenFileDialog
				{
					Filter = "Piktogramos (*.ico)|*.ico",
					CheckFileExists = true,
					Title = "Pasirinkti aplanko piktogramą"
				};
				if (openFileDialog.ShowDialog(dialog) != DialogResult.OK)
				{
					return;
				}
				try
				{
					imports[symbols[folder.SelectedIndex]] = ExplorerShortcuts.ReadCustomIcon(openFileDialog.FileName);
					refresh();
				}
				catch (Exception error)
				{
					status.Text = Friendly(error);
				}
			});
			Button button2 = SurfaceAction("Išsaugoti", delegate
			{
				Dictionary<string, string> dictionary = account.FolderIcons;
				try
				{
					if (imports.Count > 0)
					{
						CloudMount.PrepareStorage();
					}
					foreach (KeyValuePair<string, byte[]> item in imports)
					{
						choices[item.Key] = ExplorerShortcuts.StoreCustomIcon(directory, item.Value);
					}
					account.FolderIcons = choices;
					Persist();
					dialog.DialogResult = DialogResult.OK;
				}
				catch (Exception error)
				{
					account.FolderIcons = dictionary;
					status.Text = Friendly(error);
				}
			});
			Button button3 = SurfaceAction("Atšaukti", delegate
			{
			});
			button3.DialogResult = DialogResult.Cancel;
			dialog.CancelButton = button3;
			dialog.AcceptButton = button2;
			AppLayout.Primary(button2);
			TableLayoutPanel tableLayoutPanel2 = AppLayout.Grid(2);
			TableLayoutPanel tableLayoutPanel3 = AppLayout.Stack();
			tableLayoutPanel3.Dock = DockStyle.Bottom;
			tableLayoutPanel3.Padding = new Padding(14, 4, 14, 8);
			AppLayout.Row(tableLayoutPanel2, button2, button3);
			AppLayout.Row(table, AppLayout.PageTitle("Aplankų piktogramos", account.Name));
			AppLayout.Row(table, tableLayoutPanel);
			AppLayout.Row(tableLayoutPanel, AppLayout.Text("Aplankas"));
			AppLayout.Row(tableLayoutPanel, folder);
			AppLayout.Row(tableLayoutPanel, AppLayout.Text("Išvaizda"));
			AppLayout.Row(tableLayoutPanel, theme);
			AppLayout.Row(tableLayoutPanel, applyAll);
			AppLayout.Row(tableLayoutPanel, preview);
			AppLayout.Row(tableLayoutPanel, button);
			AppLayout.Row(tableLayoutPanel, AppLayout.Text("„Windows“ jas parodys kitą kartą prijungus šį diską.", null, AppLayout.Muted));
			AppLayout.Row(tableLayoutPanel, status);
			AppLayout.Row(tableLayoutPanel3, tableLayoutPanel2);
			dialog.Controls.Add(tableLayoutPanel3);
			preview.Disposed += delegate
			{
				if (preview.Image != null)
				{
					preview.Image.Dispose();
				}
			};
			folder.SelectedIndex = 0;
			if (dialog.ShowDialog(this) == DialogResult.OK)
			{
				Report("Piktogramos išsaugotos. Jos bus pritaikytos vėl prijungus „OneDrive“ diską.");
			}
		}
		finally
		{
			if (dialog != null)
			{
				((IDisposable)dialog).Dispose();
			}
		}
	}

	internal MultiCloudWindow(bool restore, bool firstRun = false, bool updated = false)
	{
		Text = "KJJG Drive";
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		base.ClientSize = new Size(Math.Min(1110, Math.Max(640, workingArea.Width - 36)), Math.Min(740, Math.Max(420, workingArea.Height - 66)));
		MinimumSize = new Size(640, 420);
		base.AutoScaleMode = AutoScaleMode.Dpi;
		base.StartPosition = FormStartPosition.CenterScreen;
		Font = new Font("Segoe UI", 10f);
		BackColor = AppLayout.Canvas;
		ForeColor = AppLayout.Ink;
		base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		DoubleBuffered = true;
		base.ResizeRedraw = true;
		TableLayoutPanel tableLayoutPanel = AppLayout.Body(this);
		loadingBanner = AppLayout.Card();
		loadingBanner.AccessibleName = "Diskų įkėlimo būsena";
		loadingBanner.BackColor = AppLayout.RoseTint;
		AppLayout.ConfigureMessage(loadingMessage, "Vykdomas veiksmas");
		loadingBar.AccessibleName = "Vyksta įkėlimas";
		loadingBar.AccessibleRole = AccessibleRole.ProgressBar;
		loadingBar.Height = 8;
		loadingBar.Dock = DockStyle.Top;
		loadingBar.Margin = new Padding(3, 0, 3, 2);
		AppLayout.Row(loadingBanner, loadingMessage);
		AppLayout.Row(loadingBanner, loadingBar);
		AppLayout.Row(tableLayoutPanel, loadingBanner);
		loadingBanner.Hide();
		AppLayout.ConfigureMessage(status, "Pranešimas");
		status.Padding = new Padding(9, 6, 9, 6);
		AppLayout.Row(tableLayoutPanel, status);
		dashboard = AppLayout.Stack();
		settings = AppLayout.Stack();
		CreateOverview(tableLayoutPanel);
		CreateCopiesPage(tableLayoutPanel);
		AppLayout.Row(tableLayoutPanel, dashboard);
		AppLayout.Row(tableLayoutPanel, settings);
		accountRow = AppLayout.Stack(3);
		accountRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		accountRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		accountRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		accounts.Dock = DockStyle.Fill;
		accounts.DropDownStyle = ComboBoxStyle.DropDownList;
		accounts.AccessibleName = "Debesies paskyra";
		add = SurfaceAction("+ Paskyra", delegate
		{
		});
		add.Anchor = AnchorStyles.Right;
		add.Dock = DockStyle.None;
		add.AccessibleName = "Pridėti debesies paskyrą";
		AttachMenu(add, new ToolStripMenuItem("Pridėti kitą „OneDrive“ paskyrą", null, delegate
		{
			AddAccount("onedrive");
		}), new ToolStripMenuItem("Google Drive", null, delegate
		{
			AddAccount("drive");
		}));
		AppLayout.Row(accountRow, AppLayout.Text("Paskyra"), accounts, add);
		AppLayout.Row(dashboard, AppLayout.PageTitle("Diskai", "Prijunkite paskyrą, atverkite diską arba patikrinkite debesies talpą."));
		AppLayout.Row(dashboard, accountRow);
		TableLayoutPanel tableLayoutPanel2 = AppLayout.Card();
		AppLayout.ConfigureMessage(connection, "Disko būsena");
		connection.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
		AppLayout.Row(tableLayoutPanel2, connection);
		space = AppLayout.Stack();
		AppLayout.ConfigureMessage(quota, "Laisva vieta debesyje");
		quota.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
		AppLayout.ConfigureMessage(usage, "Užimta ir bendra debesies talpa");
		usage.ForeColor = AppLayout.Muted;
		meter.Dock = DockStyle.Fill;
		meter.Height = 8;
		meter.AccessibleName = "Užimtos debesies vietos procentai";
		AppLayout.Row(space, quota);
		AppLayout.Row(space, meter);
		AppLayout.Row(space, usage);
		AppLayout.Row(tableLayoutPanel2, space);
		primary = SurfaceAction("Prijungti diską", delegate
		{
			if (Selected == null)
			{
				add.ContextMenuStrip.Show(primary, new Point(0, primary.Height));
			}
			else if (mounts.ContainsKey(Selected.Key))
			{
				OpenSelected(personal: false);
			}
			else
			{
				AttachSelected();
			}
		});
		AppLayout.Primary(primary);
		own = SurfaceAction("Mano failai", delegate
		{
			OpenSelected(personal: true);
		});
		actions = SurfaceAction("Veiksmai", delegate
		{
		});
		update = new ToolStripMenuItem("Atnaujinti talpą", null, delegate
		{
			RefreshSelected();
		});
		disconnect = SurfaceAction("Atjungti diską", DetachSelected);
		ToolStripMenuItem shortcuts = new ToolStripMenuItem("Aplankų nuorodos", null, delegate
		{
			OpenShortcuts();
		});
		detachAll = SurfaceAction("Atjungti visus", DetachAll);
		detachAll.AccessibleName = "Atjungti visus diskus";
		recycleBin = SurfaceAction("Šiukšlinė", OpenRecycleBin);
		recycleBin.AccessibleName = "OneDrive šiukšlinė naršyklėje";
		AttachMenu(actions, update, shortcuts);
		actions.ContextMenuStrip.Opening += delegate
		{
			shortcuts.Enabled = Selected != null && mounts.ContainsKey(Selected.Key);
		};
		TableLayoutPanel tableLayoutPanel3 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel3, own, actions);
		TableLayoutPanel tableLayoutPanel4 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel4, primary, disconnect);
		AppLayout.Row(tableLayoutPanel2, tableLayoutPanel4);
		AppLayout.Row(tableLayoutPanel2, tableLayoutPanel3);
		TableLayoutPanel tableLayoutPanel5 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel5, detachAll, recycleBin);
		AppLayout.Row(tableLayoutPanel2, tableLayoutPanel5);
		diskRename = SurfaceAction("Pervadinti diską", Rename);
		shareFile = SurfaceAction("Vieša nuoroda…", ChooseFileToShare);
		TableLayoutPanel tableLayoutPanel6 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel6, diskRename, shareFile);
		AppLayout.Row(tableLayoutPanel2, tableLayoutPanel6);
		AppLayout.Row(dashboard, tableLayoutPanel2);
		TableLayoutPanel tableLayoutPanel7 = AppLayout.Stack(2);
		tableLayoutPanel7.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel7.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		letters.Dock = DockStyle.Fill;
		letters.MinimumSize = new Size(74, 0);
		letters.DropDownStyle = ComboBoxStyle.DropDownList;
		letters.AccessibleName = "Disko raidė";
		AppLayout.Row(tableLayoutPanel7, AppLayout.Text("Disko raidė"), letters);
		startup.AutoSize = true;
		startup.Text = "Automatiškai prijungti šį diską";
		TableLayoutPanel tableLayoutPanel8 = AppLayout.Card();
		TableLayoutPanel tableLayoutPanel9 = AppLayout.Card();
		AppLayout.Row(settings, AppLayout.PageTitle("Nustatymai", "Paskyros, disko raidės ir programos paleidimas."));
		ContextMenuStrip accountMenu = new ContextMenuStrip();
		Button chooseAccount = SurfaceAction("Pasirinkti paskyrą", delegate
		{
		});
		chooseAccount.ContextMenuStrip = accountMenu;
		chooseAccount.Disposed += delegate
		{
			accountMenu.Dispose();
		};
		chooseAccount.Click += delegate
		{
			if (!busy)
			{
				accountMenu.Items.Clear();
				foreach (CloudProfile profile in ActiveProfiles)
				{
					ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(profile.Name);
					EventHandler value = delegate
					{
						accounts.SelectedItem = profile;
					};
					toolStripMenuItem.Click += value;
					accountMenu.Items.Add(toolStripMenuItem);
				}
				if (accountMenu.Items.Count > 0)
				{
					accountMenu.Show(chooseAccount, new Point(0, chooseAccount.Height));
				}
			}
		};
		AppLayout.Row(tableLayoutPanel8, chooseAccount);
		AppLayout.ConfigureMessage(settingsAccount, "Tvarkoma paskyra");
		settingsAccount.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
		rename = SurfaceAction("Keisti pavadinimą", Rename);
		folderIcons = SurfaceAction("OneDrive aplankų piktogramos", EditFolderIcons);
		AppLayout.Row(tableLayoutPanel8, settingsAccount);
		AppLayout.Row(tableLayoutPanel8, tableLayoutPanel7);
		AppLayout.Row(tableLayoutPanel8, startup);
		AppLayout.Row(tableLayoutPanel8, rename);
		AppLayout.Row(tableLayoutPanel8, folderIcons);
		AppLayout.Row(settings, tableLayoutPanel8);
		AppLayout.Row(tableLayoutPanel9, AppLayout.Text("Automatinis paleidimas", new Font("Segoe UI", 13f, FontStyle.Bold)));
		autoLaunch.AutoSize = true;
		autoLaunch.Text = "Paleisti KJJG su „Windows“";
		AppLayout.Row(tableLayoutPanel9, autoLaunch);
		settingsDetachAll = SurfaceAction("Atjungti visus diskus", DetachAll);
		AppLayout.Row(tableLayoutPanel9, settingsDetachAll);
		AppLayout.Row(settings, tableLayoutPanel9);
		AppLayout.Row(tableLayoutPanel9, AppLayout.Text("Mokykla", new Font("Segoe UI", 13f, FontStyle.Bold)));
		AppLayout.Row(tableLayoutPanel9, SurfaceAction("Mokyklos diskas", delegate
		{
			Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--local")
			{
				UseShellExecute = true
			});
		}));
		AppLayout.Row(tableLayoutPanel9, SurfaceAction("Atverti „Teams“", delegate
		{
			Browse("https://teams.microsoft.com/");
		}));
		AppLayout.Row(tableLayoutPanel9, SurfaceAction("Išjungti programą", ExitSafely));
		ShowPage(0);
		try
		{
			profiles = CloudProfiles.Load();
		}
		catch (Exception ex)
		{
			Exception error = ex;
			profiles = new List<CloudProfile>();
			base.Shown += delegate
			{
				Report(error.Message, error: true);
			};
		}
		tray.Icon = base.Icon;
		tray.Text = Text;
		tray.DoubleClick += delegate
		{
			Show();
			base.WindowState = FormWindowState.Normal;
			Activate();
		};
		tray.ContextMenu = new ContextMenu(new MenuItem[7]
		{
			new MenuItem("Atverti paskyrų langą", delegate
			{
				Show();
				base.WindowState = FormWindowState.Normal;
				Activate();
			}),
			new MenuItem("Atverti pasirinktą diską", delegate
			{
				OpenSelected(personal: false);
			}),
			new MenuItem("Atjungti pasirinktą diską", delegate
			{
				DetachSelected();
			}),
			new MenuItem("Pristabdyti sinchronizavimą", delegate
			{
				SetCopies(enable: false);
			}),
			new MenuItem("Atjungti visus diskus", delegate
			{
				DetachAll();
			}),
			new MenuItem("-"),
			new MenuItem("Išjungti programą", delegate
			{
				ExitSafely();
			})
		});
		tray.ContextMenu.Popup += delegate
		{
			CloudProfile selected = Selected;
			bool flag = selected != null && mounts.ContainsKey(selected.Key);
			tray.ContextMenu.MenuItems[1].Enabled = flag;
			tray.ContextMenu.MenuItems[2].Enabled = flag && !busy && selected != copying;
			tray.ContextMenu.MenuItems[3].Enabled = selected?.HasAutomaticCopies ?? false;
			tray.ContextMenu.MenuItems[4].Enabled = !busy && mounts.Count > 0;
		};
		base.FormClosing += delegate(object sender, FormClosingEventArgs e)
		{
			if (!canClose && e.CloseReason == CloseReason.UserClosing && (busy || mounts.Count != 0 || KeepsRunning))
			{
				e.Cancel = true;
				Hide();
				tray.ShowBalloonTip(2200, Text, "Diskų valdymas pasiekiamas pranešimų srityje.", ToolTipIcon.Info);
			}
		};
		base.FormClosed += delegate
		{
			tray.Dispose();
			copyTimer.Dispose();
		};
		base.Disposed += delegate
		{
			loadingAnimation.Dispose();
		};
		loadingAnimation.Tick += delegate
		{
			AnimateLoading();
		};
		base.VisibleChanged += delegate
		{
			if (!base.IsDisposed && !base.Disposing)
			{
				UpdateLoadingIndicator();
			}
		};
		accounts.SelectedIndexChanged += delegate
		{
			if (!loading)
			{
				ShowAccount();
			}
		};
		letters.SelectedIndexChanged += delegate
		{
			if (!loading)
			{
				ControlsState();
			}
		};
		startup.CheckedChanged += delegate
		{
			CloudProfile selected = Selected;
			if (loading || busy || selected == null)
			{
				return;
			}
			selected.RestoreAtLogon = startup.Checked;
			try
			{
				Persist();
			}
			catch (Exception ex2)
			{
				Report(ex2.Message, error: true);
			}
		};
		autoLaunch.CheckedChanged += delegate
		{
			if (loading)
			{
				return;
			}
			try
			{
				CloudProfiles.Save(profiles, Application.ExecutablePath, autoLaunch.Checked);
			}
			catch (Exception ex2)
			{
				Report(ex2.Message, error: true);
				ShowCopySettings();
			}
		};
		autoCopy.CheckedChanged += delegate
		{
			if (!updatingCopyAccount)
			{
				SetCopies(CopyAccount, autoCopy.Checked);
			}
		};
		copyTimer.Tick += delegate
		{
			RunCopies();
		};
		copyTimer.Start();
		Bind(null);
		int num = profiles.Count((CloudProfile profile) => profile.IsDuplicate);
		if (num > 0)
		{
			Report("Pasikartojantys „OneDrive“ įrašai · " + num + ". Jų diskai nebus jungiami. Naudokite sąraše paliktą paskyrą.");
		}
		if (updated)
		{
			base.Shown += async delegate
			{
				try
				{
					Persist();
				}
				catch (Exception ex2)
				{
					Report(ex2.Message, error: true);
				}
				await RestoreDisks(hide: false);
			};
			return;
		}
		if (profiles.Count != 0)
		{
			if (restore)
			{
				base.Shown += async delegate
				{
					await RestoreDisks(hide: true);
				};
				return;
			}
			if (!firstRun)
			{
				return;
			}
		}
		base.Shown += delegate
		{
			BeginInvoke((Action)delegate
			{
				if (Selected == null)
				{
					AddAccount("onedrive");
				}
				else
				{
					AttachSelected();
				}
			});
		};
	}

	protected override void OnResizeBegin(EventArgs e)
	{
		if (!resizingWindow)
		{
			resizingWindow = true;
			SuspendLayout();
		}
		base.OnResizeBegin(e);
	}

	protected override void OnResizeEnd(EventArgs e)
	{
		if (resizingWindow)
		{
			resizingWindow = false;
			ResumeLayout(performLayout: true);
			QueueOverviewLayout();
			Invalidate(invalidateChildren: true);
		}
		base.OnResizeEnd(e);
	}

	protected override void WndProc(ref Message message)
	{
		if (message.Msg == 74)
		{
			string path = UpgradeHandoff.ReadSharedFile(message.LParam);
			if (path != null)
			{
				BeginInvoke((Action)delegate
				{
					ShareFile(path);
				});
				message.Result = (IntPtr)1;
				return;
			}
		}
		if (UpgradeHandoff.UpdateMessage != 0 && message.Msg == (int)UpgradeHandoff.UpdateMessage)
		{
			if (!upgradeRequested)
			{
				upgradeRequested = true;
				BeginInvoke(new Action(ExitSafely));
			}
			message.Result = (IntPtr)1;
		}
		else
		{
			base.WndProc(ref message);
		}
	}

	private static Button SurfaceAction(string title, Action run)
	{
		Button button = AppLayout.Action(title, run);
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderColor = AppLayout.Border;
		button.FlatAppearance.MouseOverBackColor = AppLayout.RoseTint;
		button.ForeColor = AppLayout.DeepWine;
		button.BackColor = Color.White;
		button.Padding = new Padding(12, 4, 12, 4);
		button.UseVisualStyleBackColor = false;
		return button;
	}

	private static void AttachMenu(Button button, params ToolStripItem[] items)
	{
		ContextMenuStrip menu = new ContextMenuStrip();
		menu.Font = new Font("Segoe UI", 10f);
		menu.ForeColor = AppLayout.DeepWine;
		menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors());
		menu.ShowImageMargin = false;
		menu.Items.AddRange(items);
		button.ContextMenuStrip = menu;
		button.Click += delegate
		{
			menu.Show(button, new Point(0, button.Height));
		};
		button.Disposed += delegate
		{
			menu.Dispose();
		};
	}

	private void Bind(CloudProfile keep)
	{
		loading = true;
		accounts.Items.Clear();
		foreach (CloudProfile activeProfile in ActiveProfiles)
		{
			accounts.Items.Add(activeProfile);
		}
		accounts.SelectedItem = keep;
		if (accounts.SelectedIndex < 0 && accounts.Items.Count > 0)
		{
			accounts.SelectedIndex = 0;
		}
		loading = false;
		ShowAccount();
	}

	private void ShowAccount()
	{
		loading = true;
		CloudProfile selected = Selected;
		letters.Items.Clear();
		if (selected != null && mounts.ContainsKey(selected.Key))
		{
			letters.Items.Add(selected.Letter);
		}
		else
		{
			foreach (string item in Drive.Letters())
			{
				letters.Items.Add(item);
			}
		}
		if (selected != null && !string.IsNullOrEmpty(selected.Letter) && letters.Items.Contains(selected.Letter))
		{
			letters.SelectedItem = selected.Letter;
		}
		else if (letters.Items.Contains((selected != null && selected.Provider == "drive") ? "G:" : "O:"))
		{
			letters.SelectedItem = ((selected != null && selected.Provider == "drive") ? "G:" : "O:");
		}
		else if (letters.Items.Count > 0)
		{
			letters.SelectedIndex = 0;
		}
		startup.Checked = selected?.RestoreAtLogon ?? false;
		if (selected != null && overviewQuotas.TryGetValue(selected.Key, out var value))
		{
			ShowCapacity(value);
		}
		else
		{
			meter.Value = 0;
			meter.Visible = false;
			quota.Text = "Debesies talpa";
			usage.Text = ((selected != null && quotaRequests.Contains(selected.Key)) ? "Tikrinama talpa…" : "Pasirinkite „Atnaujinti talpą“.");
		}
		Report((selected == null) ? "Pridėkite „OneDrive“ arba „Google Drive“ paskyrą." : "");
		loading = false;
		ControlsState();
	}

	private void ControlsState()
	{
		CloudProfile selected = Selected;
		bool flag = selected != null && mounts.ContainsKey(selected.Key);
		bool flag2 = File.Exists(CloudMount.Engine);
		add.Enabled = !busy && flag2;
		accountRow.Visible = selected != null;
		accounts.Enabled = !busy;
		Button button = rename;
		Button button2 = diskRename;
		bool flag3 = (startup.Enabled = !busy && selected != null);
		flag3 = (button2.Enabled = flag3);
		button.Enabled = flag3;
		shareFile.Enabled = !busy && selected != null && mounts.ContainsKey(selected.Key);
		folderIcons.Visible = selected != null && selected.Provider == "onedrive";
		folderIcons.Enabled = !busy;
		recycleBin.Visible = selected != null && selected.Provider == "onedrive";
		recycleBin.Enabled = !busy && !findingRecycleBin;
		update.Enabled = !busy && selected != null && (flag || selected != copying) && !quotaRequests.Contains(selected.Key);
		detachAll.Enabled = !busy && mounts.Count > 0;
		settingsDetachAll.Enabled = detachAll.Enabled;
		letters.Enabled = !busy && !flag && selected != null;
		primary.Text = ((selected == null) ? "Pridėti paskyrą" : (flag ? "Atverti diską" : "Prijungti diską"));
		primary.Enabled = !busy && (flag || (flag2 && (selected == null || (selected != copying && !temporaryQuotaRequests.Contains(selected.Key) && letters.SelectedItem != null))));
		own.Visible = flag;
		own.Enabled = !busy && flag;
		disconnect.Enabled = !busy && flag && selected != copying;
		Button button3 = actions;
		flag3 = (space.Visible = selected != null);
		button3.Visible = flag3;
		actions.Enabled = !busy;
		connection.Text = ((selected == null) ? "Prijunkite debesies diską" : ((selected == connectingAccount) ? "Jungiamasi…" : (flag ? (selected.Letter + "  ·  Prijungta") : "Diskas neprijungtas")));
		connection.ForeColor = (flag ? Color.FromArgb(16, 95, 67) : AppLayout.DeepWine);
		settingsAccount.Text = ((selected == null) ? "Pirmiausia pridėkite paskyrą" : selected.Name);
		ShowCopySettings();
		tray.Visible = busy || mounts.Count > 0 || KeepsRunning;
		UpdateLoadingIndicator();
		RenderOverview();
	}

	private void UpdateLoadingIndicator()
	{
		bool flag = connectingAccount != null || signingInProvider != null || quotaRequests.Count != 0;
		if (flag)
		{
			CloudProfile cloudProfile = ((quotaRequests.Count == 1) ? ActiveProfiles.FirstOrDefault((CloudProfile profile) => quotaRequests.Contains(profile.Key)) : null);
			loadingMessage.Text = ((connectingAccount != null) ? ("Jungiamasi prie disko „" + connectingAccount.Name + "“…") : ((signingInProvider != null) ? ("Jungiamasi prie „" + signingInProvider + "“…") : ((cloudProfile != null) ? ("Tikrinama disko „" + cloudProfile.Name + "“ talpa…") : "Tikrinama diskų talpa…")));
		}
		loadingBanner.Visible = flag;
		loadingAnimation.Enabled = flag && base.Visible;
	}

	private void Persist()
	{
		CloudProfiles.Save(profiles, Application.ExecutablePath);
	}

	private void ShowCopySettings()
	{
		bool flag = loading;
		loading = true;
		CloudProfile selected = Selected;
		bool flag2 = ActiveProfiles.Any((CloudProfile profile) => profile.HasAutomaticCopies || (profile.RestoreAtLogon && Drive.ValidLetter(profile.Letter)));
		autoLaunch.Checked = CloudProfiles.LaunchAtLogon() ?? flag2;
		autoLaunch.Enabled = !busy;
		loading = flag;
		RefreshCopyPage();
	}

	private void SaveCopySources(CloudProfile account, List<FileCopyRule> rules)
	{
		List<FileCopyRule> copyRules = account.CopyRules;
		bool copyEnabled = account.CopyEnabled;
		account.CopyRules = rules;
		account.CopyEnabled = copyEnabled && rules.Count > 0;
		try
		{
			Persist();
			nextCopy = DateTime.MinValue;
			Report("Kopijų sąrašas išsaugotas.");
		}
		catch (Exception ex)
		{
			account.CopyRules = copyRules;
			account.CopyEnabled = copyEnabled;
			Report(ex.Message, error: true);
		}
		ControlsState();
	}

	private void SetCopies(bool enable)
	{
		SetCopies(Selected, enable);
	}

	private void SetCopies(CloudProfile account, bool enable)
	{
		if (account == null || busy || (enable && account.CopyRules.Count == 0))
		{
			return;
		}
		bool copyEnabled = account.CopyEnabled;
		account.CopyEnabled = enable;
		try
		{
			Persist();
			copyMessages.Remove(account.Key);
			if (enable)
			{
				nextCopy = DateTime.MinValue;
			}
		}
		catch (Exception ex)
		{
			account.CopyEnabled = copyEnabled;
			Report(ex.Message, error: true);
		}
		if (!base.Visible && mounts.Count == 0 && !KeepsRunning)
		{
			Close();
		}
		else
		{
			ControlsState();
		}
	}

	private async void RunCopies()
	{
		if (busy || copying != null || exitRequested || DateTime.UtcNow < nextCopy)
		{
			return;
		}
		nextCopy = DateTime.UtcNow.AddMinutes(5.0);
		foreach (var account in profiles.Where(p => p.HasAutomaticCopies && !temporaryQuotaRequests.Contains(p.Key)).ToArray())
		{
			copying = account;
			ControlsState();
			bool temporary = !mounts.TryGetValue(account.Key, out var engine);
			try
			{
				if (temporary)
				{
					engine = new CloudMount(account);
					await Task.Run(() => engine.Start());
				}
				var issues = new List<string>();
				foreach (var rule in account.CopyRules.ToArray())
				{
					if (exitRequested || !account.HasAutomaticCopies) break;
					if (!account.CopyRules.Contains(rule)) continue;
					try
					{
						await Task.Run(() => FileCopies.Copy(engine, account.Key, rule));
						copyTimes[rule.Key] = DateTime.Now;
					}
					catch (Exception error) { issues.Add(Friendly(error)); }
				}
				copyMessages[account.Key] = issues.Count == 0 ? "Paskutinė patikra " + DateTime.Now.ToString("HH:mm") : "Kopijavimas nebaigtas. " + issues[0];
			}
			catch (Exception error) { copyMessages[account.Key] = Friendly(error); }
			if (temporary && engine != null)
			{
				try { await Task.Run(engine.Dispose); }
				catch (Exception error) { copyMessages[account.Key] = Friendly(error); }
			}
			copying = null;
			ControlsState();
			if (exitRequested) { ExitSafely(); return; }
		}
		nextCopy = DateTime.UtcNow.AddMinutes(5.0);
		if (!Visible && mounts.Count == 0 && !KeepsRunning) Close();
	}

	private async void ExitSafely()
	{
		if (busy)
		{
			return;
		}
		if (copying != null)
		{
			exitRequested = true;
			Show();
			Report("Programa išsijungs, kai baigsis vykstanti kopija.");
			return;
		}
		Begin();
		try
		{
			CloudProfile[] array = profiles.Where((CloudProfile profile) => mounts.ContainsKey(profile.Key)).ToArray();
			foreach (CloudProfile account in array)
			{
				CloudMount engine = mounts[account.Key];
				await Task.Run(delegate
				{
					engine.Unmount(account.Letter);
					engine.Dispose();
				});
				mounts.Remove(account.Key);
			}
			if (true)
			{
			}
			canClose = true;
			Close();
		}
		catch (Exception error)
		{
			exitRequested = false;
			upgradeRequested = false;
			Show();
			base.WindowState = FormWindowState.Normal;
			Activate();
			ShowAccount();
			Report("Programa dar veikia. " + Friendly(error), error: true);
		}
		finally
		{
			if (!base.IsDisposed)
			{
				End();
			}
		}
	}

	private void Report(string message, bool error = false)
	{
		status.ForeColor = (error ? Color.Maroon : ForeColor);
		status.BackColor = (error ? Color.FromArgb(255, 239, 236) : AppLayout.RoseTint);
		status.Text = message;
		status.Visible = message.Length > 0;
		if (message.Length > 0)
		{
			RecordActivity(message);
		}
	}

	private async void AddAccount(string provider)
	{
		string providerName = ((provider == "onedrive") ? "OneDrive" : "Google Drive");
		CloudProfile account = new CloudProfile
		{
			Key = Guid.NewGuid().ToString("N"),
			Provider = provider,
			Name = providerName + " " + (profiles.Count((CloudProfile profile) => profile.Provider == provider) + 1),
			RestoreAtLogon = true
		};
		signingInProvider = ((provider == "onedrive") ? "Microsoft" : providerName);
		Begin();
		try
		{
			await EnsureDriver();
			Report((provider == "onedrive") ? "„Microsoft“ lange pasirinkite kitą paskyrą ir užbaikite prisijungimą." : "Prisijunkite paslaugos naršyklėje ir užbaikite patvirtinimą.");
			CloudMount engine = new CloudMount(account);
			try
			{
				if (await Task.Run(delegate
				{
					using Process process = engine.StartSignIn();
					process.WaitForExit();
					return process.ExitCode;
				}) != 0)
				{
					throw new IOException("Prisijungimas nebaigtas.");
				}
				if (provider == "onedrive")
				{
					account.OneDriveIdentity = CloudProfiles.OneDriveIdentityFromConfig(account.Directory);
					CloudProfile cloudProfile = ((account.OneDriveIdentity == null) ? null : ActiveProfiles.FirstOrDefault((CloudProfile profile) => profile.OneDriveIdentity == account.OneDriveIdentity));
					if (account.OneDriveIdentity == null || cloudProfile != null)
					{
						engine.DiscardUnregisteredSignIn();
						if (cloudProfile == null)
						{
							throw new IOException("Nepavyko nustatyti „OneDrive“ disko. Bandykite prisijungti iš naujo.");
						}
						Bind(cloudProfile);
						Report("Šis „OneDrive“ jau pridėtas kaip „" + cloudProfile.Name + "“. Norėdami pridėti kitą diską, „Microsoft“ lange pasirinkite kitą paskyrą.");
						return;
					}
				}
			}
			finally
			{
				if (engine != null)
				{
					((IDisposable)engine).Dispose();
				}
			}
			signingInProvider = null;
			profiles.Add(account);
			Persist();
			Bind(account);
			await ConnectAccount(account, letters.SelectedItem as string);
		}
		catch (Exception error)
		{
			Report(Friendly(error), error: true);
		}
		finally
		{
			signingInProvider = null;
			End();
		}
	}

	private void Rename()
	{
		CloudProfile selected = Selected;
		if (busy || selected == null)
		{
			return;
		}
		Form form = new Form();
		form.Text = "Pervadinti diską";
		form.ClientSize = new Size(490, 218);
		form.MinimumSize = new Size(465, 225);
		form.BackColor = AppLayout.Canvas;
		form.ForeColor = AppLayout.Ink;
		form.Icon = base.Icon;
		form.Font = Font;
		form.AutoScaleMode = AutoScaleMode.Dpi;
		form.StartPosition = FormStartPosition.CenterParent;
		form.FormBorderStyle = FormBorderStyle.Sizable;
		form.MaximizeBox = false;
		form.MinimizeBox = false;
		form.ShowInTaskbar = false;
		using Form form2 = form;
		TableLayoutPanel table = AppLayout.Body(form2);
		TableLayoutPanel tableLayoutPanel = AppLayout.Card();
		AppLayout.Row(table, tableLayoutPanel);
		TextBox textBox = new TextBox();
		textBox.Text = selected.Name;
		textBox.Dock = DockStyle.Fill;
		textBox.MinimumSize = new Size(300, 0);
		textBox.MaxLength = 70;
		TextBox textBox2 = textBox;
		Button button = SurfaceAction("Išsaugoti", delegate
		{
		});
		Button button2 = SurfaceAction("Atšaukti", delegate
		{
		});
		AppLayout.Primary(button);
		button.DialogResult = DialogResult.OK;
		button2.DialogResult = DialogResult.Cancel;
		TableLayoutPanel tableLayoutPanel2 = AppLayout.Grid(2);
		AppLayout.Row(tableLayoutPanel2, button, button2);
		AppLayout.Row(tableLayoutPanel, AppLayout.Text("Naujas pavadinimas"));
		AppLayout.Row(tableLayoutPanel, textBox2);
		AppLayout.Row(tableLayoutPanel, tableLayoutPanel2);
		form2.AcceptButton = button;
		form2.CancelButton = button2;
		if (form2.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(textBox2.Text))
		{
			return;
		}
		string name = selected.Name;
		selected.Name = textBox2.Text.Trim();
		try
		{
			Persist();
			Bind(selected);
			int num = copyAccount.Items.IndexOf(selected);
			if (num >= 0)
			{
				updatingCopyAccount = true;
				copyAccount.Items[num] = selected;
				updatingCopyAccount = false;
			}
		}
		catch (Exception ex)
		{
			selected.Name = name;
			updatingCopyAccount = false;
			Bind(selected);
			Report(ex.Message, error: true);
		}
	}

	private async void AttachSelected()
	{
		CloudProfile account = Selected;
		string requested = letters.SelectedItem as string;
		if (busy || account == null || requested == null || account == copying || temporaryQuotaRequests.Contains(account.Key))
		{
			return;
		}
		Begin();
		try
		{
			await ConnectAccount(account, requested);
		}
		catch (Exception error)
		{
			Report(Friendly(error), error: true);
		}
		finally
		{
			End();
		}
	}

	private async Task EnsureDriver()
	{
		if (!CloudMount.HasWinFsp())
		{
			Report("Diegiama disko tvarkyklė. Jei „Windows“ paprašys, patvirtinkite diegimą.");
			await Task.Run(delegate
			{
				DriverSetup.Ensure();
			});
		}
	}

	private async Task ConnectAccount(CloudProfile account, string requested)
	{
		if (requested == null)
		{
			throw new IOException("Nėra laisvos disko raidės.");
		}
		Report("");
		await Mount(account, requested, installDriver: true);
		Persist();
		ShowAccount();
	}

	private async Task Mount(CloudProfile account, string requested, bool installDriver = false)
	{
		if (account.IsDuplicate || (account.OneDriveIdentity != null && ActiveProfiles.Any((CloudProfile profile) => profile != account && profile.OneDriveIdentity == account.OneDriveIdentity && mounts.ContainsKey(profile.Key))))
		{
			throw new IOException("Šis „OneDrive“ diskas jau prijungtas.");
		}
		connectingAccount = account;
		try
		{
			RecordActivity("Jungiamasi prie disko „" + account.Name + "“…");
			ControlsState();
			if (installDriver)
			{
				await EnsureDriver();
			}
			if (!CloudMount.HasWinFsp())
			{
				throw new IOException("Virtualiam diskui pirmiausia įdiekite „WinFsp“.");
			}
			CloudMount engine = new CloudMount(account);
			await Task.Run(delegate
			{
				try
				{
					engine.Start(forMount: true);
					engine.Mount(requested);
				}
				catch
				{
					engine.Dispose();
					throw;
				}
			});
			account.Letter = requested;
			mounts.Add(account.Key, engine);
		}
		finally
		{
			connectingAccount = null;
		}
		RecordActivity(account.Name + " · prijungta " + requested);
		if (account.Provider == "onedrive")
		{
			RefreshMountedIcons(requested);
		}
		RefreshQuota(account, manual: false);
	}

	private async void RefreshMountedIcons(string letter)
	{
		try
		{
			await Task.Run(delegate
			{
				ExplorerShortcuts.RefreshDriveIcons(letter);
			});
		}
		catch (Exception error)
		{
			if (!base.IsDisposed && !base.Disposing)
			{
				RecordActivity("Nepavyko atnaujinti aplankų piktogramų. " + Friendly(error));
			}
		}
	}

	private async Task RestoreDisks(bool hide)
	{
		CloudProfile[] wanted = ActiveProfiles.Where((CloudProfile cloudProfile) => cloudProfile.RestoreAtLogon && Drive.ValidLetter(cloudProfile.Letter)).ToArray();
		if (!CloudMount.HasWinFsp() || wanted.Length == 0)
		{
			return;
		}
		Begin();
		if (hide)
		{
			Hide();
		}
		try
		{
			List<string> failures = new List<string>();
			foreach (var account in wanted)
			{
				try { await Mount(account, account.Letter); }
				catch (Exception error) { failures.Add(account.Name + " · " + Friendly(error)); }
			}
			ShowAccount();
			if (failures.Count > 0)
			{
				Show();
				Report(string.Join(Environment.NewLine, failures), error: true);
			}
		}
		catch (Exception error)
		{
			Show();
			Report(Friendly(error), error: true);
		}
		finally
		{
			End();
		}
	}

	private void DetachSelected()
	{
		if (Selected != null)
		{
			DetachAccounts(new CloudProfile[1] { Selected }, turnOffRestore: true);
		}
	}

	private void DetachAll()
	{
		DetachAccounts(profiles.Where((CloudProfile profile) => mounts.ContainsKey(profile.Key)).ToArray(), turnOffRestore: false);
	}

	private async void DetachAccounts(CloudProfile[] accountsToDetach, bool turnOffRestore)
	{
		if (busy || accountsToDetach.Length == 0)
		{
			return;
		}
		Begin();
		List<string> blocked = new List<string>();
		int detached = 0;
		try
		{
			foreach (CloudProfile account in accountsToDetach)
			{
				if (!mounts.TryGetValue(account.Key, out var engine))
				{
					continue;
				}
				if (account == copying)
				{
					blocked.Add(account.Name + " · vyksta atsarginis kopijavimas.");
					continue;
				}
				try
				{
					await Task.Run(delegate
					{
						engine.Unmount(account.Letter);
					});
				}
				catch (Exception error)
				{
					blocked.Add(account.Name + " · " + Friendly(error));
					continue;
				}
				mounts.Remove(account.Key);
				if (turnOffRestore)
				{
					account.RestoreAtLogon = false;
				}
				detached++;
				try
				{
					await Task.Run(delegate
					{
						engine.Dispose();
					});
				}
				catch (Exception error)
				{
					RecordActivity("Diskas atjungtas. " + Friendly(error));
				}
			}
			if (true)
			{
			}
			if (turnOffRestore && detached > 0)
			{
				Persist();
			}
			ShowAccount();
			string message = "Atjungtų diskų skaičius · " + detached + ".";
			if (blocked.Count > 0)
			{
				string text = message;
				message = text + Environment.NewLine + "Liko prijungti:" + Environment.NewLine + string.Join(Environment.NewLine, blocked);
			}
			if (!turnOffRestore && !base.Visible)
			{
				Show();
				ShowPage(1);
			}
			Report(message, blocked.Count > 0);
		}
		catch (Exception error)
		{
			Report(Friendly(error), error: true);
		}
		finally
		{
			End();
		}
	}

	private void RefreshSelected()
	{
		if (!busy && Selected != null)
		{
			RefreshQuota(Selected, manual: true);
		}
	}

	private async void RefreshQuota(CloudProfile account, bool manual)
	{
		if (!quotaRequests.Add(account.Key))
		{
			return;
		}
		CloudMount engine;
		bool temporary = !mounts.TryGetValue(account.Key, out engine);
		if (temporary)
		{
			temporaryQuotaRequests.Add(account.Key);
		}
		if (manual)
		{
			Report("");
		}
		ControlsState();
		try
		{
			long[] values = await Task.Run(delegate
			{
				if (temporary)
				{
					using CloudMount cloudMount = new CloudMount(account);
					cloudMount.Start();
					return ReadQuota(cloudMount);
				}
				return ReadQuota(engine);
			});
			if (!base.IsDisposed && !base.Disposing && (temporary || (mounts.TryGetValue(account.Key, out var current) && current == engine)))
			{
				overviewQuotas[account.Key] = values;
				if (Selected == account)
				{
					ShowCapacity(values);
				}
				if (manual)
				{
					Report("Talpa atnaujinta.");
				}
			}
		}
		catch (Exception error)
		{
			if (!base.IsDisposed && !base.Disposing && manual)
			{
				Report("Talpos atnaujinti nepavyko. " + Friendly(error), error: true);
			}
		}
		finally
		{
			quotaRequests.Remove(account.Key);
			temporaryQuotaRequests.Remove(account.Key);
			if (!base.IsDisposed && !base.Disposing)
			{
				ControlsState();
			}
		}
	}

	private static long[] ReadQuota(CloudMount engine)
	{
		Dictionary<string, object> result = engine.Request("operations/about", new
		{
			fs = "KJJG:"
		}, 10000);
		long count = CloudMount.GetCount(result, "total");
		long count2 = CloudMount.GetCount(result, "free");
		if (count > 0 && count2 >= 0 && count2 <= count)
		{
			return new long[3]
			{
				count,
				count2,
				count - count2
			};
		}
		long count3 = CloudMount.GetCount(result, "used");
		if (count3 < 0)
		{
			throw new IOException("Debesies paslauga nepateikė talpos duomenų.");
		}
		return new long[3] { -1L, -1L, count3 };
	}

	private void ShowCapacity(long[] values)
	{
		CultureInfo cultureInfo = CultureInfo.GetCultureInfo("lt-LT");
		bool flag = values[0] > 0;
		quota.Text = (flag ? ("Laisva " + ((double)values[1] / 1073741824.0).ToString("N2", cultureInfo) + " GB") : "Laisvos vietos paslauga nenurodo");
		usage.Text = "Užimta " + ((double)values[2] / 1073741824.0).ToString("N2", cultureInfo) + " GB" + (flag ? (" iš " + ((double)values[0] / 1073741824.0).ToString("N2", cultureInfo) + " GB") : "");
		meter.Visible = flag;
		if (flag)
		{
			meter.Value = (int)Math.Round(100.0 - 100.0 * (double)values[1] / (double)values[0]);
		}
	}

	private void OpenSelected(bool personal)
	{
		CloudProfile selected = Selected;
		if (selected == null || !mounts.ContainsKey(selected.Key))
		{
			return;
		}
		try
		{
			string text = selected.Letter + "\\";
			if (personal)
			{
				string text2 = Path.Combine(text, "failai");
				string text3 = Path.Combine(text, "Mano failai");
				text = ((Directory.Exists(text3) || !Directory.Exists(text2)) ? text3 : text2);
				Directory.CreateDirectory(text);
			}
			Browse(text);
		}
		catch (Exception error)
		{
			Report(Friendly(error), error: true);
		}
	}

	private void OpenShortcuts()
	{
		CloudProfile selected = Selected;
		if (selected == null || !mounts.ContainsKey(selected.Key))
		{
			return;
		}
		try
		{
			Browse(ExplorerShortcuts.Create(selected.Letter + "\\", selected.Directory, selected.FolderIcons));
		}
		catch (Exception error)
		{
			Report(Friendly(error), error: true);
		}
	}

	private async void OpenRecycleBin()
	{
		CloudProfile account = Selected;
		if (busy || findingRecycleBin || account == null || account.Provider != "onedrive")
		{
			return;
		}
		findingRecycleBin = true;
		recycleBin.Enabled = false;
		RenderOverview();
		mounts.TryGetValue(account.Key, out var engine);
		string target = null;
		try
		{
			target = await Task.Run(() => OneDriveRecycleBin.Find(account.Directory, (engine == null) ? null : ((Action)delegate
			{
				engine.Request("operations/about", new
				{
					fs = "KJJG:"
				}, 6500);
			})));
		}
		catch (Exception)
		{
		}
		finally
		{
			findingRecycleBin = false;
			if (!base.IsDisposed && !base.Disposing)
			{
				recycleBin.Enabled = !busy;
				RenderOverview();
			}
		}
		if (!base.IsDisposed && !base.Disposing)
		{
			Report((target == null) ? ("Naršyklėje pasirinkite „" + account.Name + "“ paskyrą ir atverkite „Šiukšlinė“.") : ("Naršyklėje atveriama „" + account.Name + "“ šiukšlinė. Patikrinkite, ar prisijungėte tinkama paskyra."));
			Browse(target ?? "https://onedrive.com/");
		}
	}

	private void Browse(string target)
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(target);
			processStartInfo.UseShellExecute = true;
			Process.Start(processStartInfo);
		}
		catch (Exception ex)
		{
			Report(ex.Message, error: true);
		}
	}

	private void Begin()
	{
		busy = true;
		ControlsState();
	}

	private void End()
	{
		busy = false;
		if (upgradeRequested && !canClose)
		{
			ExitSafely();
		}
		else if (!base.Visible && mounts.Count == 0 && !KeepsRunning)
		{
			Close();
		}
		else
		{
			ControlsState();
		}
	}

	private static string Friendly(Exception error)
	{
		return (error is WebException) ? "Ryšys su debesimi arba disko paslauga nepavyko. Patikrinkite prisijungimą, ryšį ir „WinFsp“." : error.Message;
	}

	private void ChooseFileToShare()
	{
		CloudProfile selected = Selected;
		if (busy || selected == null || !mounts.ContainsKey(selected.Key))
		{
			return;
		}
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.InitialDirectory = selected.Letter + "\\";
		openFileDialog.Title = "Pasirinkite debesies failą";
		openFileDialog.CheckFileExists = true;
		openFileDialog.RestoreDirectory = true;
		using OpenFileDialog openFileDialog2 = openFileDialog;
		if (openFileDialog2.ShowDialog(this) == DialogResult.OK)
		{
			ShareFile(openFileDialog2.FileName);
		}
	}

	internal static string SharePath(string path, out string letter)
	{
		letter = null;
		if (string.IsNullOrEmpty(path) || path.Length < 4 || path[1] != ':' || path[2] != '\\' || path.LastIndexOf(':') != 1)
		{
			throw new IOException("Pasirinkite vieną failą iš per KJJG prijungto debesies disko.");
		}
		string fullPath = Path.GetFullPath(path);
		letter = fullPath.Substring(0, 2).ToUpperInvariant();
		if (!Drive.ValidLetter(letter) || fullPath.Length <= 3 || string.IsNullOrEmpty(Path.GetFileName(fullPath)))
		{
			throw new IOException("Pasirinkite vieną failą iš per KJJG prijungto debesies disko.");
		}
		return fullPath.Substring(3).Replace('\\', '/');
	}

	private async void ShareFile(string path)
	{
		if (confirmingShare || base.IsDisposed || base.Disposing)
		{
			return;
		}
		if (!base.Visible)
		{
			Show();
		}
		if (base.WindowState == FormWindowState.Minimized)
		{
			base.WindowState = FormWindowState.Normal;
		}
		Activate();
		if (busy)
		{
			MessageBox.Show(this, "Palaukite, kol baigsis dabartinis veiksmas, ir pabandykite dar kartą.", "Vieša nuoroda");
			return;
		}
		confirmingShare = true;
		bool started = false;
		try
		{
			string letter;
			string remote = SharePath(path, out letter);
			CloudProfile account = ActiveProfiles.FirstOrDefault((CloudProfile profile) => profile.Letter == letter && mounts.ContainsKey(profile.Key));
			if (account == null)
			{
				throw new IOException("Pasirinkite failą iš per KJJG prijungto debesies disko.");
			}
			CloudMount engine = mounts[account.Key];
			if (!engine.OwnsDrive(letter))
			{
				throw new IOException("Pasirinktas diskas šiuo metu neprijungtas per KJJG.");
			}
			string fileName = Path.GetFileName(remote);
			if (MessageBox.Show(this, "Sukurti viešą nuorodą į failą „" + fileName + "“ diske „" + account.Name + "“?\n\nKiekvienas, gavęs nuorodą, galės peržiūrėti arba atsisiųsti šį failą.", "Vieša nuoroda", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes || base.IsDisposed || base.Disposing || busy)
			{
				return;
			}
			Begin();
			started = true;
			Report("Kuriama vieša nuoroda…");
			string link = await Task.Run(delegate
			{
				if (!engine.OwnsDrive(letter) || !File.Exists(Path.Combine(letter + "\\", remote.Replace('/', '\\'))))
				{
					throw new IOException("Pasirinkto failo nepavyko rasti prijungtame diske.");
				}
				return CloudMount.CreatePublicFileLink(account.Provider, remote, engine.Request);
			});
			if (!base.IsDisposed && !base.Disposing)
			{
				Report("Vieša nuoroda sukurta.");
				ShowPublicLink(link);
			}
		}
		catch (Exception ex)
		{
			if (!base.IsDisposed && !base.Disposing)
			{
				string text = ((ex is WebException) ? "Patikrinkite interneto ryšį ir ar paskyrai leidžiama bendrinti viešai." : ex.Message);
				Report("Nepavyko sukurti viešos nuorodos. " + text, error: true);
				MessageBox.Show(this, "Nepavyko sukurti viešos nuorodos. " + text, "Vieša nuoroda", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			}
		}
		finally
		{
			confirmingShare = false;
			if (started && !base.IsDisposed && !base.Disposing)
			{
				End();
			}
		}
	}

	private void ShowPublicLink(string link)
	{
		Form dialog = new Form
		{
			Text = "Vieša nuoroda",
			ClientSize = new Size(560, 185),
			BackColor = AppLayout.Canvas,
			Font = Font,
			Icon = base.Icon,
			StartPosition = FormStartPosition.CenterParent,
			FormBorderStyle = FormBorderStyle.FixedDialog,
			MaximizeBox = false,
			MinimizeBox = false,
			ShowInTaskbar = false
		};
		try
		{
			TableLayoutPanel table = AppLayout.Body(dialog);
			AppLayout.Row(table, AppLayout.Text("Nuorodą gali atidaryti kiekvienas, kas ją turi."));
			TextBox input = new TextBox
			{
				ReadOnly = true,
				Text = link,
				Dock = DockStyle.Fill
			};
			AppLayout.Row(table, input);
			TableLayoutPanel tableLayoutPanel = AppLayout.Grid(2);
			Button button = SurfaceAction("Uždaryti", delegate
			{
				dialog.Close();
			});
			Button button2 = SurfaceAction("Kopijuoti nuorodą", delegate
			{
				try
				{
					Clipboard.SetText(link);
					dialog.Close();
				}
				catch (ExternalException)
				{
					input.Focus();
					input.SelectAll();
				}
			});
			AppLayout.Primary(button2);
			AppLayout.Row(tableLayoutPanel, button2, button);
			AppLayout.Row(table, tableLayoutPanel);
			dialog.AcceptButton = button2;
			dialog.CancelButton = button;
			dialog.ShowDialog(this);
		}
		finally
		{
			if (dialog != null)
			{
				((IDisposable)dialog).Dispose();
			}
		}
	}
}


