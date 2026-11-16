using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Api;

public sealed class LoaderPackageInfo
{
	public LoaderRoot Root { get; init; }

	public string Url { get; init; } = string.Empty;

	public string Hash { get; init; } = string.Empty;

	public long Size { get; init; }
}
