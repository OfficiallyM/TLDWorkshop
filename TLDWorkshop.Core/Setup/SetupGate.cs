using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Setup;

// Makes sure the game can load mods before one is installed, so every way of asking for a mod behaves the same.
public static class SetupGate
{
	// States that setup cannot fix are refused here, because offering to set up would only fail after the user agreed.
	public static void ThrowIfBlocked(SetupStatus status)
	{
		if (status.State == SetupState.GameNotFound)
		{
			throw new SetupBlockedException(status.State, "Could not find The Long Drive in any Steam library.");
		}

		if (status.State == SetupState.UnsupportedBranch)
		{
			if (status.Game is null)
			{
				throw new SetupBlockedException(status.State, "The game is on a branch the modloader does not support. Switch to the stable branch.");
			}

			GameBranchNotSupportedException unsupported = new(status.Game.Branch);

			throw new SetupBlockedException(status.State, unsupported.Message, unsupported);
		}

		if (status.State == SetupState.IncompatibleGame)
		{
			throw new SetupBlockedException(status.State, "The game has probably been updated and the client needs an update too.");
		}
	}

	// The whole check, for a caller with nothing to do between reading the status and offering setup.
	public static async Task EnsureReadyAsync(
		ISetupService setup,
		IUserPrompter prompter,
		string modSlug,
		string modName,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		SetupStatus status = await setup.GetStatusAsync(cancellationToken);
		ThrowIfBlocked(status);
		await EnsureReadyAsync(setup, prompter, status, modSlug, modName, progress, cancellationToken);
	}

	// Offers to set the game up if it needs it. The status must already have passed ThrowIfBlocked.
	// Throws InstallCancelledException if the user declines, and SetupBlockedException if setting up did not make the game ready.
	public static async Task EnsureReadyAsync(
		ISetupService setup,
		IUserPrompter prompter,
		SetupStatus status,
		string modSlug,
		string modName,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		// Honours the opt-in setting, which is the user's standing permission to patch again without being asked.
		if (status.State == SetupState.NeedsRepatch)
		{
			status = await setup.ApplyAutoRepatchAsync(progress, cancellationToken);
		}

		if (status.State == SetupState.Ready)
		{
			return;
		}

		SetupRequiredRequest request = new() { ModSlug = modSlug, ModName = modName, State = status.State };

		if (await prompter.ResolveSetupRequiredAsync(request, cancellationToken) == SetupRequiredChoice.Cancel)
		{
			throw new InstallCancelledException();
		}

		SetupStatus after = status.State switch
		{
			SetupState.NeedsRepatch => await setup.RepatchAsync(progress, cancellationToken),
			SetupState.LoaderIncomplete => await setup.RepairAsync(progress, cancellationToken),
			_ => await setup.SetUpAsync(progress, cancellationToken),
		};

		if (after.State != SetupState.Ready)
		{
			throw new SetupBlockedException(after.State, "The game is still not ready for mods after setting it up, so the mod was not installed.");
		}
	}
}
