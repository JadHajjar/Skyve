using Skyve.Domain.Enums;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Skyve.Domain.Systems;

public interface IWorkshopService
{
	bool IsReady { get; }

	Task ClearCache();
	Task<IEnumerable<IWorkshopTag>> GetAvailableTags();
	IWorkshopInfo? GetInfo(IPackageIdentity identity);
	Task<IWorkshopInfo?> GetInfoAsync(IPackageIdentity identity);
	IPackage GetPackage(IPackageIdentity identity);
	Task<IPackage> GetPackageAsync(IPackageIdentity identity);
	Task<(IEnumerable<IWorkshopInfo> Mods, int TotalCount)> GetWorkshopItemsByUserAsync(object userId, WorkshopQuerySorting sorting = WorkshopQuerySorting.DateCreated, string? query = null, string[]? requiredTags = null, bool all = false, int? limit = null, int? page = null, string[]? excludedTags = null, bool includeCreditedMods = true, WorkshopFeed feed = WorkshopFeed.All);
	Task<(IEnumerable<IWorkshopInfo> Mods, int TotalCount)> QueryFilesAsync(WorkshopQuerySorting sorting, WorkshopSearchTime searchTime = WorkshopSearchTime.AllTime, string? query = null, string[]? requiredTags = null, bool all = false, int? limit = null, int? page = null, string[]? excludedTags = null, WorkshopFeed feed = WorkshopFeed.All, bool includeCreditedMods = true);

#if CS2
	event Action? OnContextAvailable;
	event Action? OnLogin;
	event Action? OnLogout;

	bool IsLoggedIn { get; }
	bool IsLoginPending { get; set; }
	bool IsAvailable { get; }

	Task Initialize();
	Task<bool> Login();
	Task<bool> Login(string email, string password, bool rememberMe);
	Task VerifyIntegrity();
	Task RunSync();
	Task RunDownSync();
	Task RunUpSync();
	Task<string?> GetActivePlaysetId();
	Task<List<IPlayset>> GetPlaysets(bool localOnly);
	Task<IPlayset?> GetCurrentPlayset();
	Task<bool> ToggleVote(IPackageIdentity packageIdentity);
	Task<IModCommentsInfo?> GetComments(IPackageIdentity packageIdentity, int page = 1, int limit = 20);
	Task<IModComment?> PostNewComment(IPackageIdentity packageIdentity, string comment);
	IAuthor? GetUser(IUser? user);
	Task<IAuthor?> GetUserAsync(IUser? user);
	IEnumerable<IUser> GetKnownUsers();
	ILink? GetCommentsPageUrl(IPackageIdentity packageIdentity);
	bool IsLocal(IPackageIdentity identity);
	Task Shutdown();
	void RepairContext();
	void CancelActions();
	Task<bool> Logout();
	bool IsInfoQueued(IPackageIdentity identity);
	Task<IPlayset?> GetPlayset(string playsetId, string? playsetVersion = null);
	Task ReleaseLock();
#endif
}
