namespace TLDWorkshop.Core.Install;

public interface IInstallStore
{
	IReadOnlyList<InstalledMod> GetInstalledMods();

	InstalledMod? GetInstalledMod(string slug);

	IReadOnlyList<InstalledFile> GetFiles(string slug);

	// Every mod that has recorded ownership of this path.
	IReadOnlyList<InstalledFile> GetOwners(string path);

	// Atomically replaces the mod's record and its whole file list.
	void RecordInstall(InstalledMod mod, IReadOnlyList<InstalledFile> files);

	void RemoveMod(string slug);
}
