using TLDWorkshop.Core.Api;

namespace TLDWorkshop.Core.Install;

public interface IModInstaller
{
	IReadOnlyList<InstalledMod> GetInstalledMods();

	// A null version installs the mod's current version. Dependencies that are not installed yet are installed first, after the user approves them.
	// Throws ModNotFoundException, DependencyResolutionException, InstallCancelledException or PartialInstallException.
	Task<InstallResult> InstallAsync(
		string slug,
		string? version = null,
		IProgress<DownloadProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Returns false if the mod was not installed. Throws UninstallCancelledException if the user backs out.
	Task<bool> UninstallAsync(string slug, CancellationToken cancellationToken = default);
}
