using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public sealed record InstalledMod
{
	public required string Slug { get; init; }

	public required string Version { get; init; }

	public required PackageType PackageType { get; init; }

	public required DateTimeOffset InstalledAt { get; init; }

	// True when it was installed only because another mod needed it, and not asked for directly.
	public bool IsDependency { get; init; }
}
