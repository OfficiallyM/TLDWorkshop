using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Discovery;

public sealed record ModInventoryResult
{
	// Mods this client tracks, without the loader's own packages.
	public required IReadOnlyList<InstalledMod> Installed { get; init; }

	// What could be told about each local mod, by slug. A listing here means it looks like that workshop mod.
	public IReadOnlyDictionary<string, DetectedMod> Local { get; init; } = new Dictionary<string, DetectedMod>();

	// Mods in the Mods folder that it does not track. Empty after adopting, unless something stopped a file being taken over.
	public required IReadOnlyList<DetectedMod> Found { get; init; }

	// True when the Mods folder could not be read, so Found is not the whole picture.
	public bool FolderUnreadable { get; init; }
}
