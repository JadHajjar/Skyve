using System.Collections.Generic;

namespace Skyve.Domain.Systems;
public interface ILoadOrderHelper
{
	IEnumerable<IPackage> GetOrderedMods();
	IEnumerable<T> OrderMods<T>(IEnumerable<T> mods) where T : IPackage;
}
