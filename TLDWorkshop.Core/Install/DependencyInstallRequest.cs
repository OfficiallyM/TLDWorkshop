using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

// Asks the user to approve installing dependencies that are not present yet.
public sealed record DependencyInstallRequest
{
	public required string ModSlug { get; init; }

	public required string ModName { get; init; }

	// Everything that will be installed besides the mod itself, in install order.
	public required IReadOnlyList<DependencyDto> Dependencies { get; init; }
}
