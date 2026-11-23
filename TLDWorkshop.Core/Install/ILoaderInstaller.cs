namespace TLDWorkshop.Core.Install;

public interface ILoaderInstaller
{
	// How many progress steps an install, repair or removal reports, which is one per root.
	int StepCount { get; }

	// Brings both loader packages in line with the backend's active release, skipping any that already match.
	Task<LoaderInstallResult> InstallAsync(
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Like InstallAsync, but a package only counts as up to date if every tracked file also matches its recorded hash.
	// A file the user has edited goes through the normal Overwrite or Cancel prompt.
	Task<LoaderInstallResult> RepairAsync(
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Removes the files of both packages and nothing else, so installed mods are left alone. The game must be unpatched first.
	Task UninstallAsync(
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Compares every tracked file on disk with its recorded hash. A file that cannot be read is skipped instead of reported.
	Task<IReadOnlyList<LoaderFileProblem>> VerifyAsync(CancellationToken cancellationToken = default);

	// Needs the network. True when the backend's active release differs from what is installed.
	Task<bool> IsUpdateAvailableAsync(CancellationToken cancellationToken = default);
}
