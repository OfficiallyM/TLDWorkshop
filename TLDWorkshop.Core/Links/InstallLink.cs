namespace TLDWorkshop.Core.Links;

public sealed record InstallLink
{
	public required string Slug { get; init; }

	// Null means the mod's current version.
	public string? Version { get; init; }
}
