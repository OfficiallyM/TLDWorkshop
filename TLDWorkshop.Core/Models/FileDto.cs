namespace TLDWorkshop.Core.Models;

public sealed record FileDto
{
	// Relative to the backend's root, so it must be resolved against the configured base address.
	public required string Url { get; init; }

	public required string Name { get; init; }

	public required PackageType PackageType { get; init; }

	public required long Size { get; init; }

	public required string Sha256 { get; init; }
}
