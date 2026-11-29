using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Core.Setup;

namespace TLDWorkshop.Core.Links;

public sealed class InstallLinkHandler : IInstallLinkHandler
{
	private readonly IWorkshopApiClient _api;
	private readonly IInstallStore _store;
	private readonly ISettingsService _settings;
	private readonly ISetupService _setup;
	private readonly IUserPrompter _prompter;
	private readonly Func<IModInstaller> _installerFactory;

	// The installer comes from a factory because creating one needs the game's folder on Linux, and a game that cannot be found should be reported by the status check first.
	public InstallLinkHandler(
		IWorkshopApiClient api,
		IInstallStore store,
		ISettingsService settings,
		ISetupService setup,
		IUserPrompter prompter,
		Func<IModInstaller> installerFactory)
	{
		_api = api;
		_store = store;
		_settings = settings;
		_setup = setup;
		_prompter = prompter;
		_installerFactory = installerFactory;
	}

	public async Task<InstallResult> HandleAsync(
		string url,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		if (!InstallLinkParser.TryParse(url, out InstallLink? link, out string? error))
		{
			throw new InvalidLinkException(error);
		}

		// Another process, such as the command line, may have changed the settings since this one last read them.
		_settings.Reload();

		// Checked before anything is looked up or asked, so a game that cannot be set up never gets as far as a confirmation.
		SetupStatus status = await _setup.GetStatusAsync(cancellationToken);
		ThrowIfBlocked(status);

		ModDetailsDto details = await _api.GetModAsync(link.Slug, cancellationToken) ?? throw new ModNotFoundException(link.Slug, null);
		string version = await ResolveVersionAsync(details, link.Version, cancellationToken);

		if (_settings.Get(SettingDefinitions.ConfirmWebInstalls))
		{
			WebInstallRequest request = new()
			{
				ModSlug = details.Slug,
				ModName = details.Name,
				Authors = details.Authors,
				Version = version,
				InstalledVersion = _store.GetInstalledMod(details.Slug)?.Version,
			};

			if (await _prompter.ResolveWebInstallAsync(request, cancellationToken) == WebInstallChoice.Cancel)
			{
				throw new InstallCancelledException();
			}
		}

		await EnsureReadyAsync(status, details, progress, cancellationToken);

		return await _installerFactory().InstallAsync(details.Slug, link.Version is null ? null : version, progress, cancellationToken);
	}

	// States that setup cannot fix are refused here, because offering to set up would only fail after the user agreed.
	private static void ThrowIfBlocked(SetupStatus status)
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

	// Returns the version as the backend spells it, so what the user is shown matches what is installed.
	private async Task<string> ResolveVersionAsync(ModDetailsDto details, string? requested, CancellationToken cancellationToken)
	{
		if (requested is null)
		{
			return details.Version.Version;
		}

		ModVersionsDto? versions = await _api.GetModVersionsAsync(details.Slug, cancellationToken);
		VersionDto? match = versions?.Versions.FirstOrDefault(v => string.Equals(v.Version, requested, StringComparison.OrdinalIgnoreCase));

		return match?.Version ?? throw new ModNotFoundException(details.Slug, requested);
	}

	private async Task EnsureReadyAsync(SetupStatus status, ModDetailsDto details, IProgress<OperationProgress>? progress, CancellationToken cancellationToken)
	{
		// Honours the opt-in setting, which is the user's standing permission to patch again without being asked.
		if (status.State == SetupState.NeedsRepatch)
		{
			status = await _setup.ApplyAutoRepatchAsync(progress, cancellationToken);
		}

		if (status.State == SetupState.Ready)
		{
			return;
		}

		SetupRequiredRequest request = new() { ModSlug = details.Slug, ModName = details.Name, State = status.State };

		if (await _prompter.ResolveSetupRequiredAsync(request, cancellationToken) == SetupRequiredChoice.Cancel)
		{
			throw new InstallCancelledException();
		}

		SetupStatus after = status.State switch
		{
			SetupState.NeedsRepatch => await _setup.RepatchAsync(true, progress, cancellationToken),
			SetupState.LoaderIncomplete => await _setup.RepairAsync(true, progress, cancellationToken),
			_ => await _setup.SetUpAsync(true, progress, cancellationToken),
		};

		if (after.State != SetupState.Ready)
		{
			throw new SetupBlockedException(after.State, "The game is still not ready for mods after setting it up, so the mod was not installed.");
		}
	}
}
