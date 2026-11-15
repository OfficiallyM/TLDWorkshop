namespace TLDWorkshop.Core.Models;

public sealed record ManifestModDto
{
	public required string Slug { get; init; }

	public required string Name { get; init; }

	public required IReadOnlyList<string> Authors { get; init; }

	public required string Description { get; init; }

	public string? Category { get; init; }

	public ThumbnailDto? Thumbnail { get; init; }

	public required VersionDto Version { get; init; }

	// Slugs only, the manifest does not carry dependency names.
	public required IReadOnlyList<string> Dependencies { get; init; }
}
