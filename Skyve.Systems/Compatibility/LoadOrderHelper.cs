using Extensions;

using Skyve.Compatibility.Domain.Enums;
using Skyve.Compatibility.Domain.Interfaces;
using Skyve.Domain;
using Skyve.Domain.Systems;

using System.Collections.Generic;
using System.Linq;

namespace Skyve.Systems.Compatibility;

internal class LoadOrderHelper : ILoadOrderHelper
{
	private readonly CompatibilityManager _compatibilityManager;
	private readonly IPackageManager _packageManager;
	private readonly ISkyveDataManager _skyveDataManager;

	public LoadOrderHelper(IPackageManager packageManager, ICompatibilityManager compatibilityManager, ISkyveDataManager skyveDataManager)
	{
		_packageManager = packageManager;
		_skyveDataManager = skyveDataManager;
		_compatibilityManager = (CompatibilityManager)compatibilityManager;
	}

	public IEnumerable<IPackage> GetOrderedMods()
	{
		return OrderMods(_packageManager.Packages);
	}

	/// <summary>
	/// Orders the mods so that every mod loads after the mods it requires and the mods it should load after.
	/// Mods without constraints between them keep the order they were given in.
	/// A cycle in the constraints is broken by loading its earliest mod first.
	/// </summary>
	public IEnumerable<T> OrderMods<T>(IEnumerable<T> mods) where T : IPackage
	{
		var entities = mods.Distinct(x => x.Id).Select((x, i) => new ModInfo<T>(x, i)).ToList();

		if (entities.Count == 0)
		{
			return [];
		}

		var entitiesById = entities.ToDictionary(x => x.Mod.Id);

		foreach (var entity in entities)
		{
			var interactions = _skyveDataManager.GetPackageCompatibilityInfo(entity.Mod)?.Interactions;

			if (interactions is null)
			{
				continue;
			}

			var loadFirstIds = interactions
				.Where(x => x.Type is InteractionType.RequiredPackages or InteractionType.LoadAfter)
				.SelectMany(x => x.Packages ?? [])
				.Where(x => !x.IsDlc)
				.Select(x => x.Id)
				.Distinct();

			foreach (var id in loadFirstIds)
			{
				foreach (var other in GetEntities(id, entitiesById, entity.Mod.Id))
				{
					if (other.LoadsBefore.Add(entity))
					{
						entity.PendingCount++;
					}
				}
			}
		}

		var ordered = new List<T>(entities.Count);
		var ready = new SortedSet<ModInfo<T>>(entities.Where(x => x.PendingCount == 0), ModInfo<T>.IndexComparer);
		var remaining = new SortedSet<ModInfo<T>>(entities, ModInfo<T>.IndexComparer);

		while (remaining.Count > 0)
		{
			// When a cycle leaves nothing ready, load the earliest remaining mod to break it
			var next = ready.Count > 0 ? ready.Min : remaining.Min;

			ready.Remove(next);
			remaining.Remove(next);
			ordered.Add(next.Mod);

			foreach (var dependant in next.LoadsBefore)
			{
				if (remaining.Contains(dependant) && --dependant.PendingCount <= 0)
				{
					ready.Add(dependant);
				}
			}
		}

		return ordered;
	}

	private IEnumerable<ModInfo<T>> GetEntities<T>(string id, Dictionary<string, ModInfo<T>> entitiesById, string originalId) where T : IPackage
	{
		var found = new HashSet<string>();

		foreach (var packageId in GetMatchingIds(id))
		{
			if (packageId != originalId && found.Add(packageId) && entitiesById.TryGetValue(packageId, out var entity))
			{
				yield return entity;
			}
		}
	}

	private IEnumerable<string> GetMatchingIds(string id)
	{
		yield return id;

		var indexedPackage = _skyveDataManager.TryGetPackageInfo(id);

		if (indexedPackage is null)
		{
			yield break;
		}

		// Other mods of the same group, alternatives or successors also fulfill the requirement
		foreach (var item in indexedPackage.Group)
		{
			if (item.Key != id)
			{
				foreach (var package in _compatibilityManager.FindPackage(item.Value, true))
				{
					yield return package.Id;
				}
			}
		}

		foreach (var package in _compatibilityManager.FindPackage(indexedPackage, true))
		{
			yield return package.Id;
		}
	}

	private class ModInfo<T>(T mod, int index) where T : IPackage
	{
		public static readonly IComparer<ModInfo<T>> IndexComparer = Comparer<ModInfo<T>>.Create((x, y) => x.Index.CompareTo(y.Index));

		public T Mod { get; } = mod;
		public int Index { get; } = index;
		public HashSet<ModInfo<T>> LoadsBefore { get; } = [];
		public int PendingCount { get; set; }
	}
}
