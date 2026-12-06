namespace TLDWorkshop.Core.Discovery;

// One mod as the mod loader's own Manifest.json lists it. The loader writes the file, so this client only reads it.
public sealed record LoaderManifestEntry
{
	// The mod's dll in the Mods folder, which is what ties an entry to a file.
	public required string FileName { get; init; }

	public string? Name { get; init; }

	public string? Author { get; init; }

	public string? Version { get; init; }

	// Where the old workshop got the mod from. Null for a mod that never came from the workshop.
	public string? WorkshopLink { get; init; }
}
