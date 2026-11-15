using TLDWorkshop.Core.Api;

namespace TLDWorkshop.Core.Install;

public interface IModInstaller
{
	IReadOnlyList<InstalledMod> GetInstalledMods();

	// A null version installs the mod's current version. Throws ModNotFoundException or InstallCancelledException.
	Task<InstalledMod> InstallAsync(
		string slug,
		string? version = null,
		IProgress<DownloadProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Returns false if the mod was not installed.
	Task<bool> UninstallAsync(string slug, CancellationToken cancellationToken = default);
}
