namespace TLDWorkshop.Core.Install;

// Raised when other installed mods list the mod being uninstalled as a dependency.
public sealed record DependentRemovalRequest
{
	public required string ModSlug { get; init; }

	public required IReadOnlyList<string> Dependents { get; init; }
}
