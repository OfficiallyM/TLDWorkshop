using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Discovery;

// A mod in the Mods folder that this client did not install, so it has no record in the install store.
public sealed record DetectedMod
{
	// The dll's name in the Mods folder.
	public required string FileName { get; init; }

	// What the loader calls it, if the loader has seen it.
	public string? Name { get; init; }

	public string? Author { get; init; }

	// What the loader says is installed. Only a guide: it is not always the workshop's version string.
	public string? Version { get; init; }

	public ManifestModDto? Listing { get; init; }

	public required DetectedModMatch Match { get; init; }
}
