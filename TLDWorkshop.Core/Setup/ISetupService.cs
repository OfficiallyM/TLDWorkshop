using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Setup;

// Owns the ordering rules, so a UI cannot get them wrong: the loader goes in before the patch, and the game is unpatched before the loader files go.
// Every operation that edits the game's assembly asks the resolver first unless confirmGameEdit is false, which is for a user who opted in to that.
// Operations throw SetupBlockedException before changing anything, SetupCancelledException if the user declines the game edit,
// and SetupPartialException if a later step fails after an earlier one succeeded. Only one operation runs at a time.
public interface ISetupService
{
	// Local only, so it is fast and works offline.
	Task<SetupStatus> GetStatusAsync(CancellationToken cancellationToken = default);

	// Needs the network. True when the backend's active loader release differs from what is installed.
	Task<bool> IsLoaderUpdateAvailableAsync(CancellationToken cancellationToken = default);

	// Installs or updates the loader (game folder, then mods folder), then patches the game.
	Task<SetupStatus> SetUpAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// The same as SetUpAsync, except loader files are also compared with their recorded hashes.
	Task<SetupStatus> RepairAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Repatches without asking, but only if the auto re-patch setting is on and a game update has undone the patch. Otherwise the status is returned unchanged.
	Task<SetupStatus> ApplyAutoRepatchAsync(
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Patches the game and touches nothing else, for when a game update has undone the patch.
	Task<SetupStatus> RepatchAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);

	// Unpatches the game, then removes the loader files. Installed mods are left alone.
	Task<SetupStatus> RemoveAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);
}
