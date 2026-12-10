namespace TLDWorkshop.Core.Updates;

// Updates the client itself. Mods and the mod loader are updated elsewhere.
public interface IUpdateService
{
	// False for a copy the installer did not put there, such as a build run from Visual Studio.
	bool IsSupported { get; }

	// Returns null when this is already the newest release.
	Task<ClientUpdate?> CheckAsync(CancellationToken cancellationToken = default);

	// The progress is a percentage.
	Task DownloadAsync(ClientUpdate update, IProgress<int>? progress = null, CancellationToken cancellationToken = default);

	// Installs a downloaded update once this process has ended, so the caller has to exit straight afterwards.
	// Any other process running from the install folder is closed by the update.
	void ApplyOnExit(ClientUpdate update, bool restart);
}
