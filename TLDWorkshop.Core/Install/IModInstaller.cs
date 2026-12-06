using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public interface IModInstaller
{
	IReadOnlyList<InstalledMod> GetInstalledMods();

	// A null version installs the mod's current version. Dependencies that are not installed yet are installed first, after the user approves them.
	// Throws ModNotFoundException, DependencyResolutionException, InstallCancelledException or PartialInstallException.
	Task<InstallResult> InstallAsync(
		string slug,
		string? version = null,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Installs the mod's current version over the installed one. Unlike InstallAsync it keeps the installed-as-a-dependency flag, because an update is not the user asking for the mod.
	// Throws what InstallAsync throws.
	Task<InstallResult> UpdateAsync(
		string slug,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Starts tracking a mod that is already in the Mods folder, such as one from the old workshop, without downloading anything.
	// Only a mod whose every file is byte for byte the workshop's current package is taken over, because anything else would record files this client cannot vouch for.
	// The file name is the mod's dll in the Mods folder.
	// Returns false, and records nothing, if any file is missing or differs, or if the mod is already installed.
	// The listing is the caller's, so taking over a whole folder of mods asks the workshop nothing more.
	Task<bool> AdoptAsync(ManifestModDto listing, string fileName, CancellationToken cancellationToken = default);

	// Returns false if the mod was not installed. Throws UninstallCancelledException if the user backs out.
	Task<bool> UninstallAsync(string slug, CancellationToken cancellationToken = default);
}
