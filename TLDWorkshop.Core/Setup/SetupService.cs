using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Core.Setup;

public sealed class SetupService : ISetupService
{
	private const string PatchingLabel = "Patching the game";
	private const string UnpatchingLabel = "Unpatching the game";

	private readonly IInstallStore _store;
	private readonly IConflictResolver _resolver;
	private readonly IGameLocator _locator;
	private readonly IGamePatchInspector _inspector;
	private readonly IGamePatcher _patcher;
	private readonly ISettingsService _settings;
	private readonly Func<string, ILoaderInstaller> _loaderFactory;

	// Two operations editing the same game at once could leave it half changed, so a second caller is turned away instead of queued.
	private readonly SemaphoreSlim _gate = new(1, 1);

	// The factory takes the game folder, so the loader is always installed into the same game that is being patched.
	public SetupService(
		IInstallStore store,
		IConflictResolver resolver,
		IGameLocator locator,
		IGamePatchInspector inspector,
		IGamePatcher patcher,
		ISettingsService settings,
		Func<string, ILoaderInstaller> loaderFactory)
	{
		_store = store;
		_resolver = resolver;
		_locator = locator;
		_inspector = inspector;
		_patcher = patcher;
		_settings = settings;
		_loaderFactory = loaderFactory;
	}

	public async Task<SetupStatus> GetStatusAsync(CancellationToken cancellationToken = default)
	{
		GameInstall? game = _locator.Locate();

		if (game is null)
		{
			return new SetupStatus { State = SetupState.GameNotFound };
		}

		PatchReport patch = _inspector.Inspect(game);
		PatchRecord? record = GetRecordFor(game);
		bool loaderInstalled = _store.GetInstalledMod(LoaderSlugs.For(LoaderRoot.Game)) is not null;

		// With nothing installed there are no tracked files to compare, so the hashing is skipped.
		IReadOnlyList<LoaderFileProblem> problems = loaderInstalled
			? await _loaderFactory(game.InstallDirectory).VerifyAsync(cancellationToken)
			: Array.Empty<LoaderFileProblem>();

		return new SetupStatus
		{
			State = DetermineState(game, patch, loaderInstalled, problems, record),
			Game = game,
			Patch = patch,
			LastPatch = record,
			LoaderInstalled = loaderInstalled,
			LoaderProblems = problems,
		};
	}

	public async Task<bool> IsLoaderUpdateAvailableAsync(CancellationToken cancellationToken = default)
	{
		GameInstall? game = _locator.Locate();

		if (game is null)
		{
			return false;
		}

		return await _loaderFactory(game.InstallDirectory).IsUpdateAvailableAsync(cancellationToken);
	}

	public Task<SetupStatus> SetUpAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		return RunExclusiveAsync(() => SetUpCoreAsync(repair: false, confirmGameEdit, progress, cancellationToken), cancellationToken);
	}

	public Task<SetupStatus> RepairAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		return RunExclusiveAsync(() => SetUpCoreAsync(repair: true, confirmGameEdit, progress, cancellationToken), cancellationToken);
	}

	public async Task<SetupStatus> ApplyAutoRepatchAsync(
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		SetupStatus status = await GetStatusAsync(cancellationToken);

		// Having turned the setting on is the user's consent to editing the game's assembly, which is why this is the one path that does not ask.
		if (status.State != SetupState.NeedsRepatch || !_settings.Get(SettingDefinitions.AutoRepatch))
		{
			return status;
		}

		return await RepatchAsync(confirmGameEdit: false, progress, cancellationToken);
	}

	public Task<SetupStatus> RepatchAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		return RunExclusiveAsync(() => RepatchCoreAsync(confirmGameEdit, progress, cancellationToken), cancellationToken);
	}

	public Task<SetupStatus> RemoveAsync(
		bool confirmGameEdit = true,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		return RunExclusiveAsync(() => RemoveCoreAsync(confirmGameEdit, progress, cancellationToken), cancellationToken);
	}

	private static SetupState DetermineState(
		GameInstall game,
		PatchReport patch,
		bool loaderInstalled,
		IReadOnlyList<LoaderFileProblem> problems,
		PatchRecord? record)
	{
		if (game.Branch == GameBranch.Beta)
		{
			return SetupState.UnsupportedBranch;
		}

		if (patch.State == PatchState.Incompatible)
		{
			return SetupState.IncompatibleGame;
		}

		// A game patched by the old client lands here too, because the loader is not tracked yet, and setup then installs it with the usual conflict prompt.
		if (!loaderInstalled)
		{
			return SetupState.NotSetUp;
		}

		if (patch.State == PatchState.Patched)
		{
			return problems.Count == 0 ? SetupState.Ready : SetupState.LoaderIncomplete;
		}

		// Without a record the game was never patched by this client, so an unpatched game is not a regression.
		return record is not null ? SetupState.NeedsRepatch : SetupState.NotSetUp;
	}

	private static bool SameDirectory(string first, string second)
	{
		return string.Equals(
			Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
			Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
			StringComparison.OrdinalIgnoreCase);
	}

	private static string ReasonFor(Exception exception)
	{
		// Their own messages say nothing was changed, which would contradict the earlier step that was kept.
		return exception is InstallCancelledException or UninstallCancelledException ? "It was cancelled." : exception.Message;
	}

	private async Task<SetupStatus> RunExclusiveAsync(Func<Task> operation, CancellationToken cancellationToken)
	{
		if (!await _gate.WaitAsync(0, cancellationToken))
		{
			throw new InvalidOperationException("Another setup operation is already running.");
		}

		try
		{
			await operation();

			return await GetStatusAsync(cancellationToken);
		}
		finally
		{
			_gate.Release();
		}
	}

	private async Task SetUpCoreAsync(bool repair, bool confirmGameEdit, IProgress<OperationProgress>? progress, CancellationToken cancellationToken)
	{
		GameInstall game = RequireGame();
		bool needsPatch = InspectForPatching(game).State != PatchState.Patched;

		// This is asked before anything is downloaded, so the user is not left waiting for a download only to be asked afterwards.
		if (needsPatch && confirmGameEdit)
		{
			await ConfirmGameEditAsync(GameEditKind.Patch, game, cancellationToken);
		}

		ILoaderInstaller loader = _loaderFactory(game.InstallDirectory);
		int stepCount = loader.StepCount + (needsPatch ? 1 : 0);
		OffsetProgress? loaderProgress = OffsetProgress.Create(progress, 0, stepCount);

		LoaderInstallResult result = repair
			? await loader.RepairAsync(loaderProgress, cancellationToken)
			: await loader.InstallAsync(loaderProgress, cancellationToken);

		if (needsPatch)
		{
			bool loaderChanged = result.Roots.Any(root => root.Outcome is LoaderRootOutcome.Installed or LoaderRootOutcome.Updated or LoaderRootOutcome.Removed);

			await PatchAsync(game, loaderChanged ? "installing the loader" : null, stepCount, stepCount, progress, cancellationToken);
		}

		RecordPatch(game, applied: needsPatch);
	}

	private async Task RepatchCoreAsync(bool confirmGameEdit, IProgress<OperationProgress>? progress, CancellationToken cancellationToken)
	{
		GameInstall game = RequireGame();
		bool needsPatch = InspectForPatching(game).State != PatchState.Patched;

		if (needsPatch)
		{
			if (confirmGameEdit)
			{
				await ConfirmGameEditAsync(GameEditKind.Patch, game, cancellationToken);
			}

			await PatchAsync(game, null, 1, 1, progress, cancellationToken);
		}

		RecordPatch(game, applied: needsPatch);
	}

	private async Task RemoveCoreAsync(bool confirmGameEdit, IProgress<OperationProgress>? progress, CancellationToken cancellationToken)
	{
		GameInstall game = RequireGame();

		// Anything that is patched can be unpatched, even on the beta branch or on a game where some other target has gone missing.
		bool needsUnpatch = _inspector.Inspect(game).Targets.Any(target => target.IsPatched);

		if (needsUnpatch && confirmGameEdit)
		{
			await ConfirmGameEditAsync(GameEditKind.Unpatch, game, cancellationToken);
		}

		ILoaderInstaller loader = _loaderFactory(game.InstallDirectory);
		int stepCount = loader.StepCount + (needsUnpatch ? 1 : 0);

		if (needsUnpatch)
		{
			progress?.Report(new OperationProgress { Label = UnpatchingLabel, Step = 1, StepCount = stepCount });

			await Task.Run(() => _patcher.Unpatch(game), cancellationToken);
		}

		// The loader files must outlive the patch, because a patched game without them will not start, so they only go once the unpatch is done.
		_store.ClearPatchRecord();

		try
		{
			await loader.UninstallAsync(OffsetProgress.Create(progress, needsUnpatch ? 1 : 0, stepCount), cancellationToken);
		}
		catch (Exception ex) when (needsUnpatch && ex is not OperationCanceledException)
		{
			throw new SetupPartialException("Removing the loader files", "unpatching the game", ReasonFor(ex), ex);
		}
	}

	private async Task PatchAsync(
		GameInstall game,
		string? completedBefore,
		int step,
		int stepCount,
		IProgress<OperationProgress>? progress,
		CancellationToken cancellationToken)
	{
		progress?.Report(new OperationProgress { Label = PatchingLabel, Step = step, StepCount = stepCount });

		try
		{
			await Task.Run(() => _patcher.Patch(game), cancellationToken);
		}
		catch (Exception ex) when (completedBefore is not null && ex is not OperationCanceledException)
		{
			// The loader stays in place, because it is valid on its own and the game does not call it while unpatched.
			throw new SetupPartialException(PatchingLabel, completedBefore, ReasonFor(ex), ex);
		}
	}

	private async Task ConfirmGameEditAsync(GameEditKind kind, GameInstall game, CancellationToken cancellationToken)
	{
		GameEditRequest request = new() { Kind = kind, AssemblyPath = game.GameAssemblyPath };

		if (await _resolver.ResolveGameEditAsync(request, cancellationToken) == GameEditChoice.Cancel)
		{
			throw new SetupCancelledException();
		}
	}

	private GameInstall RequireGame()
	{
		return _locator.Locate()
			?? throw new SetupBlockedException(SetupState.GameNotFound, "Could not find The Long Drive in any Steam library.");
	}

	// Refuses a game that cannot be patched before anything is downloaded, so the loader is never installed into a game that will not use it.
	private PatchReport InspectForPatching(GameInstall game)
	{
		if (game.Branch == GameBranch.Beta)
		{
			GameBranchNotSupportedException unsupported = new(game.Branch);

			throw new SetupBlockedException(SetupState.UnsupportedBranch, unsupported.Message, unsupported);
		}

		PatchReport report = _inspector.Inspect(game);

		if (report.State == PatchState.Incompatible)
		{
			string missing = string.Join(", ", report.Targets.Where(target => !target.MethodFound).Select(target => $"{target.Target.TypeName}.{target.Target.MethodName}"));

			throw new SetupBlockedException(SetupState.IncompatibleGame, $"The game has no {missing} to patch, so it has probably been updated and the client needs an update too.");
		}

		return report;
	}

	private PatchRecord? GetRecordFor(GameInstall game)
	{
		PatchRecord? record = _store.GetPatchRecord();

		return record is not null && SameDirectory(record.GameDirectory, game.InstallDirectory) ? record : null;
	}

	private void RecordPatch(GameInstall game, bool applied)
	{
		PatchRecord? existing = GetRecordFor(game);

		// An unchanged record is left alone so its timestamp keeps saying when the patch was applied or first taken over.
		if (!applied && existing is not null && existing.BuildId == game.BuildId)
		{
			return;
		}

		_store.RecordPatch(new PatchRecord
		{
			GameDirectory = game.InstallDirectory,
			Branch = game.Branch,
			BuildId = game.BuildId,
			PatchedAt = DateTimeOffset.UtcNow,
		});
	}
}
