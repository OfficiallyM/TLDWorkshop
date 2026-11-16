using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public interface ILoaderInstaller
{
	// Brings both loader packages in line with the backend's active release, skipping any that already match.
	Task<LoaderInstallResult> InstallAsync(
		IProgress<DownloadProgress>? progress = null,
		CancellationToken cancellationToken = default);
}
