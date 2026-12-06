using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Discovery;

public sealed record ModInventoryResult
{
	// Mods this client tracks, without the loader's own packages.
	public required IReadOnlyList<InstalledMod> Installed { get; init; }

	// Mods in the Mods folder that it does not track.
	public required IReadOnlyList<DetectedMod> Found { get; init; }

	// True when the Mods folder could not be read, so Found is not the whole picture.
	public bool FolderUnreadable { get; init; }
}
