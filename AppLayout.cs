using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiestasDrive;

internal static class AppLayout
{
	private sealed class BufferedTable : TableLayoutPanel
	{
		internal BufferedTable()
		{
			DoubleBuffered = true;
		}
	}

	private sealed class BufferedPanel : Panel
	{
		internal BufferedPanel()
		{
			DoubleBuffered = true;
		}
	}

	internal static readonly Color Canvas = Color.FromArgb(248, 243, 244);

	internal static readonly Color Ink = Color.FromArgb(42, 25, 34);

	internal static readonly Color Muted = Color.FromArgb(105, 78, 89);

	internal static readonly Color Wine = Color.FromArgb(112, 35, 61);

	internal static readonly Color DeepWine = Color.FromArgb(74, 16, 38);

	internal static readonly Color RoseTint = Color.FromArgb(246, 230, 235);

	internal static readonly Color Border = Color.FromArgb(223, 199, 208);

	internal static TableLayoutPanel Stack(int columns = 1)
	{
		BufferedTable bufferedTable = new BufferedTable();
		bufferedTable.ColumnCount = columns;
		bufferedTable.RowCount = 0;
		bufferedTable.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
		bufferedTable.AutoSize = true;
		bufferedTable.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		bufferedTable.Dock = DockStyle.Top;
		bufferedTable.Margin = new Padding(0, 0, 0, 8);
		BufferedTable bufferedTable2 = bufferedTable;
		if (columns == 1)
		{
			bufferedTable2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		}
		return bufferedTable2;
	}

	internal static void Row(TableLayoutPanel table, params Control[] children)
	{
		int row = table.RowCount++;
		table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		for (int i = 0; i < children.Length; i++)
		{
			table.Controls.Add(children[i], i, row);
			TableLayoutPanel section = children[i] as TableLayoutPanel;
			if (table.ColumnCount != 1 || section == null)
			{
				continue;
			}
			Action fit = delegate
			{
				int num = Math.Max(0, table.ClientSize.Width - table.Padding.Horizontal - section.Margin.Horizontal);
				if (num > 0 && section.MaximumSize.Width != num)
				{
					section.MaximumSize = new Size(num, 0);
				}
			};
			EventHandler resize = delegate
			{
				fit();
			};
			table.ClientSizeChanged += resize;
			section.Disposed += delegate
			{
				table.ClientSizeChanged -= resize;
			};
			fit();
		}
	}

	internal static Label Text(string text, Font font = null, Color? color = null)
	{
		Label label = new Label();
		label.Text = text;
		label.AutoSize = true;
		label.Dock = DockStyle.Fill;
		label.Margin = new Padding(3, 5, 3, 5);
		label.TextAlign = ContentAlignment.MiddleLeft;
		Label label2 = label;
		if (font != null)
		{
			label2.Font = font;
		}
		if (color.HasValue)
		{
			label2.ForeColor = color.Value;
		}
		return label2;
	}

	internal static Button Action(string text, Action action)
	{
		Button button = new Button();
		button.Text = text;
		button.AutoSize = true;
		button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		button.Dock = DockStyle.Fill;
		button.Margin = new Padding(3);
		button.Padding = new Padding(4, 3, 4, 3);
		Button button2 = button;
		button2.Click += delegate
		{
			action();
		};
		return button2;
	}

	internal static void Primary(Button button)
	{
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 0;
		button.FlatAppearance.MouseOverBackColor = DeepWine;
		button.FlatAppearance.MouseDownBackColor = DeepWine;
		Action update = delegate
		{
			button.BackColor = (button.Enabled ? Wine : RoseTint);
			button.ForeColor = (button.Enabled ? Color.White : Muted);
		};
		button.EnabledChanged += delegate
		{
			update();
		};
		update();
	}

	internal static TableLayoutPanel Card()
	{
		TableLayoutPanel tableLayoutPanel = Stack();
		tableLayoutPanel.Padding = new Padding(12, 8, 12, 8);
		tableLayoutPanel.BackColor = Color.White;
		return tableLayoutPanel;
	}

	internal static TableLayoutPanel PageTitle(string title, string description)
	{
		TableLayoutPanel tableLayoutPanel = Stack();
		Row(tableLayoutPanel, Text(title, new Font("Segoe UI", 21f, FontStyle.Bold), DeepWine));
		Row(tableLayoutPanel, Text(description, null, Muted));
		return tableLayoutPanel;
	}

	internal static TableLayoutPanel Grid(int cols)
	{
		TableLayoutPanel tableLayoutPanel = Stack(cols);
		if (cols > 1)
		{
			for (int i = 0; i < cols; i++)
			{
				tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / (float)cols));
			}
		}
		return tableLayoutPanel;
	}

	internal static TableLayoutPanel Header(string name)
	{
		TableLayoutPanel tableLayoutPanel = Stack();
		tableLayoutPanel.BackColor = DeepWine;
		tableLayoutPanel.Padding = new Padding(18, 8, 18, 8);
		Row(tableLayoutPanel, Text(name, new Font("Segoe UI", 20f, FontStyle.Bold), Color.White));
		Row(tableLayoutPanel, Text("Kauno Jono Jablonskio gimnazija", null, Color.FromArgb(250, 223, 232)));
		return tableLayoutPanel;
	}

	internal static TableLayoutPanel Body(Form form)
	{
		BufferedPanel scroll = new BufferedPanel
		{
			Dock = DockStyle.Fill,
			AutoScroll = true
		};
		TableLayoutPanel stack = Stack();
		stack.Padding = new Padding(14, 8, 14, 12);
		scroll.SizeChanged += delegate
		{
			int num = Math.Max(1, scroll.Width - SystemInformation.VerticalScrollBarWidth);
			if (stack.MaximumSize.Width != num)
			{
				stack.SuspendLayout();
				try
				{
					stack.MaximumSize = new Size(num, 0);
					stack.Width = num;
				}
				finally
				{
					stack.ResumeLayout(performLayout: true);
				}
			}
		};
		scroll.Controls.Add(stack);
		form.Controls.Add(scroll);
		return stack;
	}

	internal static void ConfigureMessage(Label label, string description)
	{
		label.AutoSize = true;
		label.Dock = DockStyle.Fill;
		label.Margin = new Padding(3, 4, 3, 4);
		label.AccessibleName = description;
	}
}

