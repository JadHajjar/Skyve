using System.Drawing;
using System.Windows.Forms;

namespace Skyve.App.UserInterface.Dropdowns;
internal class WorkshopFeedDropDown : SlickSelectionDropDown<WorkshopFeed>
{
	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);

		if (Live)
		{
			Items = [WorkshopFeed.All, WorkshopFeed.FollowedCreators];

			selectedItem = WorkshopFeed.All;
		}
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Middle)
		{
			SelectedItem = WorkshopFeed.All;
		}

		base.OnMouseClick(e);
	}

	protected override void UIChanged()
	{
		base.UIChanged();

		Height = 0;
	}

	protected override bool SearchMatch(string searchText, WorkshopFeed item)
	{
		return searchText.SearchCheck(LocaleHelper.GetGlobalText($"WorkshopFeed_{item}"));
	}

	public override void ResetValue()
	{
		SelectedItem = WorkshopFeed.All;
	}

	protected override void PaintItem(PaintEventArgs e, Rectangle rectangle, Color foreColor, HoverState hoverState, WorkshopFeed item)
	{
		var text = LocaleHelper.GetGlobalText($"WorkshopFeed_{item}");

		using var brush = new SolidBrush(foreColor);
		using var font = UI.Font(8.25F).FitTo(text, rectangle, e.Graphics);
		using var format = new StringFormat { LineAlignment = StringAlignment.Center };
		e.Graphics.DrawString(text, font, brush, rectangle, format);
	}
}
