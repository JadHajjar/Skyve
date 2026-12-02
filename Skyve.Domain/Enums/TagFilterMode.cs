namespace Skyve.Domain.Enums;

/// <summary>
/// How a tag may be used to filter a search.
/// </summary>
public enum TagFilterMode
{
	/// <summary>
	/// The tag can be used to both include and exclude items.
	/// </summary>
	All,

	/// <summary>
	/// The tag can only be used to include items.
	/// </summary>
	IncludeOnly,

	/// <summary>
	/// The tag can only be used to exclude items.
	/// </summary>
	ExcludeOnly,

	/// <summary>
	/// The tag can not be used to filter, it is only shown.
	/// </summary>
	None,
}
