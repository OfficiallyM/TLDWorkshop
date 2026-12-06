using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public interface IInstallStore
{
	IReadOnlyList<InstalledMod> GetInstalledMods();

	InstalledMod? GetInstalledMod(string slug);

	IReadOnlyList<InstalledFile> GetFiles(string slug);

	// Every mod that has recorded ownership of this path.
	IReadOnlyList<InstalledFile> GetOwners(string path);

	// The installed mods that list this slug as a dependency.
	IReadOnlyList<string> GetDependents(string slug);

	// Atomically replaces the mod's record, its whole file list and its dependency list.
	void RecordInstall(InstalledMod mod, IReadOnlyList<InstalledFile> files, IReadOnlyList<string> dependencySlugs);

	// Does nothing if the mod is not installed.
	void SetListing(string slug, string name, ThumbnailDto? thumbnail);

	void RemoveMod(string slug);

	// There is at most one record, because the client manages a single game install.
	PatchRecord? GetPatchRecord();

	// Replaces any existing record.
	void RecordPatch(PatchRecord record);

	void ClearPatchRecord();
}
