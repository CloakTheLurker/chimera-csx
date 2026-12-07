#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using Chimera.Emulation.Common.Engine;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// Tools &gt; MCP Server... &gt; Choose Tools... (issue 732): which of the tools the window runs an
	/// agent may use. One left unticked is not listed to the agent's program, and a call of it is
	/// refused with where to tick it again. The tools are shown in the areas of Chimera they belong to.
	/// </summary>
	public sealed class McpToolsForm : FormBase
	{
		private readonly ListView _list;

		protected override string WindowTitleStatic => "Choose Tools for the Agent";

		/// <param name="tools">every tool the window runs, as <see cref="EngineMcp.Tools"/> gives them</param>
		/// <param name="toolsOff">the tools that are turned off now, by name</param>
		public McpToolsForm(IReadOnlyList<EngineMcp.Tool> tools, IEnumerable<string> toolsOff)
		{
			SuspendLayout();
			ClientSize = new(UIHelper.ScaleX(660), UIHelper.ScaleY(560));
			MinimumSize = new(UIHelper.ScaleX(520), UIHelper.ScaleY(420));
			StartPosition = FormStartPosition.CenterParent;
			MinimizeBox = false;
			var margin = UIHelper.ScaleX(10);
			var width = ClientSize.Width - (2 * margin);
			var buttonWidth = UIHelper.ScaleX(110);
			var buttonHeight = UIHelper.ScaleY(26);
			var y = UIHelper.ScaleY(10);

			Label intro = Caption("Tick the tools the agent may use. One you leave unticked is not offered to it, and a call of it is refused.", margin, y, width);
			y += UIHelper.ScaleY(36);

			var lastRow = ClientSize.Height - UIHelper.ScaleY(36);
			_list = new ListView
			{
				Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
				CheckBoxes = true,
				FullRowSelect = true,
				HeaderStyle = ColumnHeaderStyle.Nonclickable,
				Location = new(margin, y),
				MultiSelect = false,
				Size = new(width, lastRow - y - UIHelper.ScaleY(10)),
				View = View.Details,
			};
			_list.Columns.Add("Tool", UIHelper.ScaleX(300));
			_list.Columns.Add("What it does", UIHelper.ScaleX(220));

			var off = new HashSet<string>(toolsOff ?? []);
			Dictionary<string, ListViewGroup> groups = [];
			foreach (var tool in tools)
			{
				if (!groups.TryGetValue(tool.Group, out var group))
				{
					group = new ListViewGroup(GroupTitle(tool.Group), HorizontalAlignment.Left);
					groups[tool.Group] = group;
					_list.Groups.Add(group);
				}
				ListViewItem row = new(tool.Name) { Group = group, Checked = !off.Contains(tool.Name), Tag = tool.Name };
				row.SubItems.Add(tool.Changes ? "changes the project" : "only looks");
				_list.Items.Add(row);
			}

			Button allowAll = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
				Location = new(margin, lastRow),
				Size = new(UIHelper.ScaleX(100), buttonHeight),
				Text = "Allow All",
			};
			allowAll.Click += (_, _) => SetAllAllowed(true);
			Button allowNone = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
				Location = new(margin + UIHelper.ScaleX(100) + UIHelper.ScaleX(8), lastRow),
				Size = new(UIHelper.ScaleX(100), buttonHeight),
				Text = "Allow None",
			};
			allowNone.Click += (_, _) => SetAllAllowed(false);

			Button ok = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
				Location = new(ClientSize.Width - margin - buttonWidth, lastRow),
				Size = new(buttonWidth, buttonHeight),
				Text = "OK",
			};
			ok.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
			Button cancel = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
				Location = new(ClientSize.Width - margin - buttonWidth - UIHelper.ScaleX(8) - buttonWidth, lastRow),
				Size = new(buttonWidth, buttonHeight),
				Text = "Cancel",
			};
			cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

			Controls.AddRange([ intro, _list, allowAll, allowNone, ok, cancel ]);
			AcceptButton = ok;
			CancelButton = cancel;
			ResumeLayout();
		}

		/// <summary>The tools left unticked, by name, in the order they are shown.</summary>
		public IReadOnlyList<string> ToolsOff
			=> _list.Items.Cast<ListViewItem>().Where(row => !row.Checked).Select(row => (string) row.Tag!).ToList();

		/// <summary>Ticks or unticks one tool, as clicking it does.</summary>
		public void SetToolAllowed(string name, bool allowed)
			=> _list.Items.Cast<ListViewItem>().First(row => (string) row.Tag! == name).Checked = allowed;

		/// <summary>Ticks or unticks every tool.</summary>
		public void SetAllAllowed(bool allowed)
		{
			foreach (ListViewItem row in _list.Items) row.Checked = allowed;
		}

		/// <summary>The area of Chimera a tool belongs to, as the list's heading says it.</summary>
		private static string GroupTitle(string group) => group switch
		{
			"status" => "Status and the picture",
			"movie" => "Input, frames and going back",
			"branches" => "Branches and markers",
			"memory" => "Memory and registers",
			"search" => "Searching memory",
			"lua" => "Lua",
			"projects" => "Projects, movies and cores",
			_ => "Other",
		};

		private static Label Caption(string text, int x, int y, int width) => new()
		{
			Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
			AutoEllipsis = true,
			AutoSize = false,
			Location = new(x, y),
			Size = new(width, UIHelper.ScaleY(30)),
			Text = text,
		};
	}
}
