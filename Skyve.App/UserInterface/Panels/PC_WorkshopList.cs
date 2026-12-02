using Skyve.App.UserInterface.Content;
using Skyve.App.UserInterface.Generic;

using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Skyve.App.UserInterface.Panels;
public class PC_WorkshopList : PanelContent
{
	private readonly IWorkshopService _workshopService;
	protected internal readonly WorkshopContentList LC_Items;

	public PC_WorkshopList() : base(false)
	{
		ServiceCenter.Get(out _workshopService);

		Padding = new Padding(0, 30, 0, 0);

		LC_Items = new(SkyvePage.Workshop, false, GetItems, GetItemText)
		{
			TabIndex = 0,
			Dock = DockStyle.Fill
		};

		LC_Items.PaginationControl!.PageSelected += PageChanged;

		Controls.Add(LC_Items);

#if CS2
		Text = "PDX Mods";
#else
		Text = "Steam Workshop";
#endif
	}

	protected override async void OnCreateControl()
	{
		base.OnCreateControl();

		await LC_Items.RefreshItems();
	}

	public override bool KeyPressed(ref Message msg, Keys keyData)
	{
		if (keyData is (Keys.Control | Keys.F))
		{
			LC_Items.TB_Search.Focus();
			LC_Items.TB_Search.SelectAll();

			return true;
		}

		return false;
	}

	protected virtual async Task<IEnumerable<IPackageIdentity>> GetItems(CancellationToken cancellationToken)
	{
		var match = Regex.Match(LC_Items.TB_Search.Text, @"^#(\d{5,})$");
		if (match.Success)
		{
			var package = await _workshopService.GetInfoAsync(new GenericPackageIdentity(Defaults.WORKSHOP_SOURCE, match.Groups[1].Value));

			if (package != null)
			{
				return [package];
			}
		}

		return await GetPackages(LC_Items.PaginationControl!.Page);
	}

	private void PageChanged(object sender, int page)
	{
		LC_Items.I_Refresh.Loading = true;

		Task.Run(LC_Items.RefreshItems);
	}

	private async Task<IEnumerable<IPackageIdentity>> GetPackages(int page)
	{
		(IEnumerable<IWorkshopInfo> Mods, int TotalCount) list;

		if (LC_Items.TB_Search.Text.StartsWith("@"))
		{
			list = await _workshopService.GetWorkshopItemsByUserAsync(
			   LC_Items.TB_Search.Text.Substring(1),
			   (WorkshopQuerySorting)(LC_Items.DD_Sorting.SelectedItem - (int)PackageSorting.WorkshopSorting),
			   null,
			   WorkshopTagsControl.SelectedTags.ToArray(),
			   limit: 30,
			   page: page,
			   excludedTags: WorkshopTagsControl.ExcludedTags.ToArray(),
			   includeCreditedMods: LC_Items.IncludeCreditedMods,
			   feed: LC_Items.Feed);
		}
		else
		{
			list = await _workshopService.QueryFilesAsync(
			   (WorkshopQuerySorting)(LC_Items.DD_Sorting.SelectedItem - (int)PackageSorting.WorkshopSorting),
			   LC_Items.DD_SearchTime.SelectedItem,
			   LC_Items.TB_Search.Text,
			   WorkshopTagsControl.SelectedTags.ToArray(),
			   limit: 30,
			   page: page,
			   excludedTags: WorkshopTagsControl.ExcludedTags.ToArray(),
			   feed: LC_Items.Feed,
			   includeCreditedMods: LC_Items.IncludeCreditedMods);
		}

		LC_Items.PaginationControl!.SetTotalCount(list.TotalCount);

		return list.Mods;
	}

	protected virtual LocaleHelper.Translation GetItemText()
	{
		return Locale.Package;
	}

	public void SetSettings(PackageSorting sorting, string[]? selectedTags, WorkshopSearchTime searchTime = WorkshopSearchTime.Month)
	{
		LC_Items.DD_Sorting.SelectedItem = sorting;
		WorkshopTagsControl.SelectedTags.Clear();
		WorkshopTagsControl.SelectedTags.AddRange(selectedTags);
		LC_Items.DD_SearchTime.SelectedItem = searchTime;
	}
}