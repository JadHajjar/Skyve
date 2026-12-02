using System.Drawing;
using System.Windows.Forms;

namespace Skyve.App.UserInterface.Generic;
public partial class WorkshopTagsContainer : SlickControl
{
	public static List<IWorkshopTag> Tags => WorkshopTagsControl.Tags;
	public static List<string> SelectedTags => WorkshopTagsControl.SelectedTags;
	public static List<string> ExcludedTags => WorkshopTagsControl.ExcludedTags;

	public event EventHandler SelectedTagChanged { add => tagControl.SelectedTagChanged += value; remove => tagControl.SelectedTagChanged -= value; }

	public void SetTags(IEnumerable<IWorkshopTag> tags)
	{
		tagControl.SetTags(tags);

		this.TryInvoke(SetControlState);
	}

	/// <summary>
	/// Filter shown above the tags while searching by a creator, like the in-game mods UI.
	/// Includes the mods the creator is credited on as a collaborator.
	/// </summary>
	public SlickCheckbox CB_IncludeCreditedMods { get; }

	public WorkshopTagsContainer()
	{
		InitializeComponent();

		CB_IncludeCreditedMods = new SlickCheckbox
		{
			Text = "IncludeCreditedMods",
			Checked = true,
			AutoSize = true,
			Cursor = Cursors.Hand,
			Visible = false,
			Anchor = AnchorStyles.Left,
		};

		SlickTip.SetTo(CB_IncludeCreditedMods, "IncludeCreditedMods_Tip");

		// Insert a row for the filter between the title and the tags
		tableLayoutPanel1.RowCount = 3;
		tableLayoutPanel1.RowStyles.Insert(1, new RowStyle());
		tableLayoutPanel1.SetRow(panel1, 2);
		tableLayoutPanel1.SetRowSpan(scroll, 3);
		tableLayoutPanel1.SetRowSpan(slickSpacer1, 3);
		tableLayoutPanel1.Controls.Add(CB_IncludeCreditedMods, 1, 1);
		tableLayoutPanel1.SetColumnSpan(CB_IncludeCreditedMods, 2);

		Dock = DockStyle.Right;
		Margin = default;
		tagControl.SelectedTagChanged += TagControl_SelectedTagChanged;
		title.Text = LocaleSlickUI.Tags.Plural.ToUpper();
		buttonClear.Text = LocaleSlickUI.Clear.ToUpper();
		SlickTip.SetTo(tagControl, "WorkshopTagsHint");
		TagControl_SelectedTagChanged(this, EventArgs.Empty);
		SetControlState();
	}

	private void SetControlState()
	{
		if (Tags.Count == 0)
		{
			tagControl.Loading = true;
			tagControl.Dock = DockStyle.Fill;
		}
		else
		{
			tagControl.Loading = false;
			tagControl.Dock = DockStyle.None;
			scroll.LinkedControl = tagControl;
		}
	}

	private void TagControl_SelectedTagChanged(object sender, EventArgs e)
	{
		title.Text = Locale.TagCount.FormatPlural(SelectedTags.Count + ExcludedTags.Count).ToUpper();

		if (SelectedTags.Count + ExcludedTags.Count > 0)
		{
			tableLayoutPanel1.ColumnStyles[2].SizeType = SizeType.AutoSize;
			title.Anchor = AnchorStyles.Left;
		}
		else
		{
			tableLayoutPanel1.ColumnStyles[2].SizeType = SizeType.Absolute;
			title.Anchor = AnchorStyles.None;
		}

		scroll_Scroll(sender, null);
	}

	protected override void UIChanged()
	{
		base.UIChanged();

		Width = UI.Scale(200);
		slickSpacer1.Width = UI.Scale(2);
		title.Font = UI.Font(6F, FontStyle.Bold);
		title.Margin = UI.Scale(new Padding(4));
		buttonClear.Font = UI.Font(6F);
		buttonClear.Padding = UI.Scale(new Padding(2, 2, 2, 1));
		buttonClear.Margin = UI.Scale(new Padding(2,2,4,2));
		CB_IncludeCreditedMods.Font = UI.Font(7.5F);
		CB_IncludeCreditedMods.Margin = UI.Scale(new Padding(4, 2, 4, 4));
	}

	protected override void DesignChanged(FormDesign design)
	{
		base.DesignChanged(design);

		BackColor = scroll.Percentage > 0 ? design.BackColor.Tint(Lum: design.IsDarkTheme ? 6 : -6) : design.AccentBackColor;
		scroll.BackColor = panel1.BackColor = design.AccentBackColor;
		title.ForeColor = design.LabelColor;
	}

	private void buttonClear_Click(object sender, EventArgs e)
	{
		tagControl.ClearTags();
	}

	private void scroll_Scroll(object sender, ScrollEventArgs? e)
	{
		var backColor = SelectedTags.Count + ExcludedTags.Count > 0 || scroll.Percentage > 0 ? FormDesign.Design.BackColor.Tint(Lum: FormDesign.Design.IsDarkTheme ? 6 : -6) : FormDesign.Design.AccentBackColor;

		if (BackColor != backColor)
		{
			BackColor = backColor;
		}
	}
}
