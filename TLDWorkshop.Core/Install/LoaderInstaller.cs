using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public sealed class LoaderInstaller : ILoaderInstaller
{
	// The game package goes first because the patcher needs the loader dll in place before it can run.
	private static readonly LoaderRoot[] Roots = { LoaderRoot.Game, LoaderRoot.Mods };

	private readonly IWorkshopApiClient _api;
	private readonly IInstallStore _store;
	private readonly Dictionary<LoaderRoot, string> _folders;
	private readonly Dictionary<LoaderRoot, ModInstaller> _installers;

	public LoaderInstaller(IWorkshopApiClient api, IInstallStore store, IConflictResolver resolver, string gameFolder, string modsFolder)
	{
		_api = api;
		_store = store;

		_folders = new Dictionary<LoaderRoot, string>
		{
			[LoaderRoot.Game] = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameFolder)),
			[LoaderRoot.Mods] = Path.TrimEndingDirectorySeparator(Path.GetFullPath(modsFolder)),
		};

		// Each root gets its own installer because staging, conflict handling and rollback all work relative to a single folder.
		_installers = Roots.ToDictionary(root => root, root => new ModInstaller(api, store, resolver, _folders[root]));
	}

	public async Task<LoaderInstallResult> InstallAsync(
		IProgress<DownloadProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		List<LoaderRootResult> results = new();

		foreach (LoaderRoot root in Roots)
		{
			try
			{
				results.Add(await SyncRootAsync(root, progress, cancellationToken));
			}
			catch (Exception ex) when (ChangedSlugs(results).Count > 0)
			{
				// A root that was already brought up to date is valid on its own and stays, so the caller is told what state things are in.
				throw new PartialInstallException(LoaderSlugs.For(root), ChangedSlugs(results), ex);
			}
		}

		return new LoaderInstallResult { Roots = results };
	}

	private static List<string> ChangedSlugs(List<LoaderRootResult> results)
	{
		return results
			.Where(result => result.Outcome is LoaderRootOutcome.Installed or LoaderRootOutcome.Updated)
			.Select(result => LoaderSlugs.For(result.Root))
			.ToList();
	}

	private async Task<LoaderRootResult> SyncRootAsync(LoaderRoot root, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
	{
		string slug = LoaderSlugs.For(root);
		InstalledMod? current = _store.GetInstalledMod(slug);
		LoaderPackageInfo? info = await _api.GetLoaderPackageInfoAsync(root, cancellationToken);

		if (info is null)
		{
			if (current is null)
			{
				return new LoaderRootResult { Root = root, Outcome = LoaderRootOutcome.NotShipped };
			}

			// The active release no longer ships anything for this root, so what an earlier release put there goes like any file a new version stops shipping.
			await _installers[root].UninstallAsync(slug, cancellationToken);

			return new LoaderRootResult { Root = root, Outcome = LoaderRootOutcome.Removed };
		}

		// A matching hash is not enough on its own, because a deleted loader file would otherwise never be put back.
		if (current is not null
			&& string.Equals(current.Version, info.Hash, StringComparison.OrdinalIgnoreCase)
			&& FilesPresent(root, slug))
		{
			return new LoaderRootResult { Root = root, Outcome = LoaderRootOutcome.UpToDate, Hash = info.Hash };
		}

		// The package is described as an ordinary file so the existing download, size check and hash check apply to it unchanged.
		FileDto file = new()
		{
			Url = info.Url,
			Name = "loader-" + root.ToString().ToLowerInvariant() + ".zip",
			PackageType = PackageType.Zip,
			Size = info.Size,
			Sha256 = info.Hash,
		};

		await _installers[root].InstallPackageAsync(slug, info.Hash, file, Array.Empty<string>(), isDependency: false, progress, cancellationToken);

		return new LoaderRootResult
		{
			Root = root,
			Outcome = current is null ? LoaderRootOutcome.Installed : LoaderRootOutcome.Updated,
			Hash = info.Hash,
		};
	}

	private bool FilesPresent(LoaderRoot root, string slug)
	{
		return _store.GetFiles(slug).All(file => File.Exists(Path.Combine(_folders[root], file.Path)));
	}
}
