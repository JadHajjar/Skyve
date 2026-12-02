using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Skyve.App.UserInterface.Generic;
public class WorkshopTagsControl : SlickControl
{
	private readonly Dictionary<IWorkshopTag, Rectangle> _tagRects = [];
	private static readonly Dictionary<IWorkshopTag, bool> _tagOpened = [];
	public static List<IWorkshopTag> Tags { get; } = [];
	public static List<string> SelectedTags { get; } = [];
	public static List<string> ExcludedTags { get; } = [];

	public event EventHandler? SelectedTagChanged;

	public void ClearTags()
	{
		SelectedTags.Clear();
		ExcludedTags.Clear();
		SelectedTagChanged?.Invoke(this, EventArgs.Empty);
		Invalidate();
	}

	private enum TagState { None, Included, Excluded }

	private static bool CanFilter(IWorkshopTag tag)
	{
		return tag.IsSelectable && tag.FilterMode is not TagFilterMode.None;
	}

	private static TagState GetState(IWorkshopTag tag)
	{
		return SelectedTags.Contains(tag.Key) ? TagState.Included : ExcludedTags.Contains(tag.Key) ? TagState.Excluded : TagState.None;
	}

	private static TagState[] GetAllowedStates(IWorkshopTag tag)
	{
		return tag.FilterMode switch
		{
			TagFilterMode.IncludeOnly => [TagState.None, TagState.Included],
			TagFilterMode.ExcludeOnly => [TagState.None, TagState.Excluded],
			TagFilterMode.None => [TagState.None],
			_ => [TagState.None, TagState.Included, TagState.Excluded],
		};
	}

	/// <summary>
	/// Clicking a tag cycles it through the states it allows: not filtered, included, then excluded.
	/// </summary>
	private static TagState GetNextState(IWorkshopTag tag)
	{
		var states = GetAllowedStates(tag);
		var index = Array.IndexOf(states, GetState(tag));

		return states[(index + 1) % states.Length];
	}

	private static void SetState(IWorkshopTag tag, TagState state)
	{
		if (!GetAllowedStates(tag).Contains(state))
		{
			state = TagState.None;
		}

		SelectedTags.Remove(tag.Key);
		ExcludedTags.Remove(tag.Key);

		if (state is TagState.Included)
		{
			SelectedTags.Add(tag.Key);
		}
		else if (state is TagState.Excluded)
		{
			ExcludedTags.Add(tag.Key);
		}
	}

	public void SetTags(IEnumerable<IWorkshopTag> tags)
	{
		Tags.AddRange(tags);

		foreach (var tag in Tags)
		{
			_tagOpened[tag] = true;
		}
	}

	protected override void UIChanged()
	{
		Font = UI.Font(7.5f);
		Padding = UI.Scale(new Padding(3));
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);

		if (e.Button != MouseButtons.Left)
		{
			return;
		}

		foreach (var tag in _tagRects)
		{
			if (!tag.Value.Contains(e.X, e.Y))
			{
				continue;
			}

			var isOpenable = tag.Key.Children.Any(x => x.UsageCount is null or not 0 || !x.IsSelectable);
			var leftHover = (!isOpenable || e.X < tag.Value.X + (tag.Value.Width / 2)) && CanFilter(tag.Key);

			if (leftHover)
			{
				SetState(tag.Key, GetNextState(tag.Key));

				SelectedTagChanged?.Invoke(this, EventArgs.Empty);
			}
			else
			{
				_tagOpened[tag.Key] = !_tagOpened.ContainsKey(tag.Key) || !_tagOpened[tag.Key];
			}

			return;
		}
	}

	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		base.OnMouseDoubleClick(e);

		if (e.Button != MouseButtons.Left)
		{
			return;
		}

		foreach (var tag in _tagRects)
		{
			if (!tag.Value.Contains(e.X, e.Y))
			{
				continue;
			}

			var isOpenable = tag.Key.Children.Any(x => x.UsageCount is null or not 0 || !x.IsSelectable);
			var leftHover = (!isOpenable || e.X < tag.Value.X + (tag.Value.Width / 2)) && CanFilter(tag.Key);

			if (leftHover && isOpenable)
			{
				// Apply the parent's state to all of its children
				var state = GetState(tag.Key);

				foreach (var item in tag.Key.Children.Where(x => (x.UsageCount is null or not 0 || !x.IsSelectable) && CanFilter(x)))
				{
					SetState(item, state);
				}

				SelectedTagChanged?.Invoke(this, EventArgs.Empty);
			}

			return;
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);

		Cursor = _tagRects.Values.Any(x => x.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		e.Graphics.SetUp(BackColor);

		using var font = UI.Font(6.75F, FontStyle.Bold);
		using var brush = new SolidBrush(FormDesign.Design.LabelColor);
		using var format = new StringFormat { Alignment = StringAlignment.Center };

		if (Loading)
		{
			DrawLoader(e.Graphics, new Rectangle(0, 0, Width, Width).CenterR(UI.Scale(new Size(32, 32))));
		}

		var cursor = PointToClient(Cursor.Position);
		var y = Padding.Top / 2;

		_tagRects.Clear();
		y = DrawTags(e, cursor, y, 0, Tags);

		Height = y;
	}

	private int DrawTags(PaintEventArgs e, Point cursor, int y, int x, IEnumerable<IWorkshopTag> tags)
	{
		foreach (var tag in tags.Where(x => x.UsageCount is null or not 0 || !x.IsSelectable))
		{
			var tagRect = Rectangle.FromLTRB(Padding.Left + x, y, Width - Padding.Right, y + UI.Scale(22));
			var hovered = HoverState.HasFlag(HoverState.Hovered) && tagRect.Contains(cursor);
			var state = GetState(tag);
			var selected = state is not TagState.None;
			var stateColor = state is TagState.Excluded ? FormDesign.Design.RedColor : FormDesign.Design.ActiveColor;
			var canFilter = CanFilter(tag);
			var isOpenable = tag.Children.Any(x => x.UsageCount is null or not 0 || !x.IsSelectable);
			var leftHover = canFilter && (!isOpenable || cursor.X < tagRect.X + (tagRect.Width / 2));
			var childHovered = false;

			_tagOpened.TryGetValue(tag, out var open);

			if (selected || (!open && IsRecursiveSelected(tag)))
			{
				var recursiveColor = selected ? stateColor : IsRecursiveIncluded(tag) ? FormDesign.Design.ActiveColor : FormDesign.Design.RedColor;

				e.Graphics.FillRoundedRectangleWithShadow(tagRect, UI.Scale(4), UI.Scale(6), (hovered ? FormDesign.Design.ButtonColor : BackColor).MergeColor(recursiveColor, selected ? 90 : 100), Color.FromArgb(selected ? 8 : 4, recursiveColor));
			}

			if (hovered)
			{
				if (!selected)
				{
					using var pen = new Pen(Color.FromArgb(75, ForeColor), 1.5f);
					e.Graphics.DrawRoundedRectangle(pen, tagRect, UI.Scale(4));
				}

				using var back = new LinearGradientBrush(tagRect, Color.FromArgb(100, FormDesign.Design.ActiveColor), Color.FromArgb(200, FormDesign.Design.ButtonColor), leftHover ? 0f : 180f);

				e.Graphics.FillRoundedRectangle(back, tagRect, UI.Scale(4));
			}

			if (canFilter)
			{
				var nextColor = GetNextState(tag) is TagState.Excluded ? FormDesign.Design.RedColor : FormDesign.Design.ActiveColor;
				using var img = IconManager.GetIcon(state is TagState.Included ? "Checked_ON" : "Checked_OFF", UI.Scale(16)).Color(selected ? stateColor : (hovered && leftHover) ? nextColor.MergeColor(ForeColor, 75) : FormDesign.Design.IconColor);
				var iconRect = tagRect.ClipWidthTo(UI.Scale(18)).CenterR(img.Size);

				e.Graphics.DrawImage(img, iconRect);

				if (state is TagState.Excluded)
				{
					// A filled checkbox with an X in the middle, matching the look of the checked state
					var boxRect = iconRect.Pad(img.Width / 8);
					using var boxBrush = new SolidBrush(stateColor);
					using var cross = IconManager.GetIcon("X", boxRect.Width).Color(stateColor.GetTextColor());

					e.Graphics.FillRoundedRectangle(boxBrush, boxRect, Math.Max(1, img.Width / 8));
					e.Graphics.DrawImage(cross, boxRect.CenterR(boxRect.Width * 3 / 4, boxRect.Height * 3 / 4));
				}
			}

			if (tag.UsageCount.HasValue && canFilter)
			{
				var rect = tagRect.Align(UI.Scale(new Size(30, 14)), ContentAlignment.MiddleRight);
				using var tinyFont = UI.Font(6F, FontStyle.Bold).FitTo(tag.UsageCount.ToString(), rect, e.Graphics);
				using var tinyFormat = new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center };
				using var tinyBrush = new SolidBrush(Color.FromArgb(200, ForeColor));

				if (!hovered && !selected)
				{
					using var back = new SolidBrush(Color.FromArgb(150, FormDesign.Design.ButtonColor));
					e.Graphics.FillRoundedRectangle(back, rect, UI.Scale(2));
				}

				e.Graphics.DrawString(tag.UsageCount.ToString(), tinyFont, tinyBrush, rect, tinyFormat);
			}

			if (canFilter || isOpenable)
			{
				_tagRects[tag] = tagRect;
			}

			var textRect = tagRect.Pad(canFilter ? UI.Scale(18) : Padding.Left, 0, canFilter ? UI.Scale(32) : Padding.Right, 0);

			y += tagRect.Height + Padding.Top;

			if (isOpenable)
			{
				using var chevron = IconManager.GetIcon(open ? "DropChevronUp" : "DropChevron", UI.Scale(10)).Color(hovered && !leftHover ? FormDesign.Design.ActiveColor.MergeColor(ForeColor, 75) : FormDesign.Design.IconColor);

				e.Graphics.DrawImage(chevron, textRect.Pad(Padding).Align(chevron.Size, ContentAlignment.MiddleRight));

				textRect.Width -= chevron.Width + Padding.Vertical;

				if (open)
				{
					var startY = y;
					y = DrawTags(e, cursor, y, x + UI.Scale(15), tag.Children);

					childHovered = HoverState.HasFlag(HoverState.Hovered) && cursor.Y > startY && cursor.Y < y;
					using var pen = new Pen(FormDesign.Design.AccentColor.MergeColor(FormDesign.Design.ActiveColor, childHovered ? 25 : 100), UI.Scale(2.5f)) { EndCap = LineCap.Round, StartCap = LineCap.Round };
					e.Graphics.DrawLine(pen, x + UI.Scale(11), startY - UI.Scale(1), x + UI.Scale(11), y - UI.Scale(3));

					y += Padding.Bottom;
				}
			}

			using var font = UI.Font(7.5f).FitToWidth(tag.Value, textRect, e.Graphics);
			using var brush = new SolidBrush(childHovered ? ForeColor.MergeColor(FormDesign.Design.ActiveColor, 25) : ForeColor);
			using var format = new StringFormat { LineAlignment = StringAlignment.Center };

			e.Graphics.DrawString(tag.Value, font, brush, textRect, format);
		}

		return y;
	}

	private bool IsRecursiveSelected(IWorkshopTag tag)
	{
		if (SelectedTags.Contains(tag.Key) || ExcludedTags.Contains(tag.Key))
		{
			return true;
		}

		return tag.Children?.Any(IsRecursiveSelected) ?? false;
	}

	private bool IsRecursiveIncluded(IWorkshopTag tag)
	{
		if (SelectedTags.Contains(tag.Key))
		{
			return true;
		}

		return tag.Children?.Any(IsRecursiveIncluded) ?? false;
	}
}
