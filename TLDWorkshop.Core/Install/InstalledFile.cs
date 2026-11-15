namespace TLDWorkshop.Core.Install;

public sealed record InstalledFile
{
	// Relative to the Mods folder, always with forward slashes.
	public required string Path { get; init; }

	public required string ModSlug { get; init; }

	// Lowercase hex.
	public required string Sha256 { get; init; }
}
