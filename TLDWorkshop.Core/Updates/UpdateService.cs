using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace TLDWorkshop.Core.Updates;

public sealed class UpdateService : IUpdateService
{
	// Deliberately fixed, with no setting or environment variable, because whatever is served from here gets run on the user's machine.
	private const string RepositoryUrl = "https://github.com/OfficiallyM/TLDWorkshop";

	private readonly Lazy<UpdateManager> _manager = new(CreateManager);

	public bool IsSupported => _manager.Value.IsInstalled;

	public async Task<ClientUpdate?> CheckAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			UpdateInfo? info = await _manager.Value.CheckForUpdatesAsync().WaitAsync(cancellationToken);

			return info is null ? null : new ClientUpdate(info);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			throw new UpdateException($"Could not check for updates: {ex.Message}", ex);
		}
	}

	public async Task DownloadAsync(ClientUpdate update, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
	{
		try
		{
			await _manager.Value.DownloadUpdatesAsync(update.Info, percent => progress?.Report(percent), cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			throw new UpdateException($"Could not download the update: {ex.Message}", ex);
		}
	}

	public void ApplyOnExit(ClientUpdate update, bool restart)
	{
		_manager.Value.WaitExitThenApplyUpdates(update.Info.TargetFullRelease, silent: !restart, restart);
	}

	private static UpdateManager CreateManager()
	{
		// Someone already running a pre-release is offered newer ones, and everyone else only gets full releases.
		bool prerelease = VelopackLocator.Current.CurrentlyInstalledVersion?.IsPrerelease == true;

		return new UpdateManager(new GithubSource(RepositoryUrl, accessToken: null, prerelease));
	}
}
