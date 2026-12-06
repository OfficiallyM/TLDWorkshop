using Avalonia.Threading;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Catalog;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Setup;
using TLDWorkshop.Ui.Dialogs;
using TLDWorkshop.Ui.ViewModels;

namespace TLDWorkshop.Ui.Services;

// Core asks every question through this, and each one becomes an in-window dialog. The safe answer is always the one Escape gives.
public sealed class UiPrompter : IUserPrompter
{
	private readonly DialogHostViewModel _dialogs;
	private readonly IInstallStore _store;
	private readonly IModCatalog _catalog;

	public UiPrompter(DialogHostViewModel dialogs, IInstallStore store, IModCatalog catalog)
	{
		_dialogs = dialogs;
		_store = store;
		_catalog = catalog;
	}

	public async Task<InstallConflictAnswer> ResolveInstallConflictAsync(InstallConflict conflict, CancellationToken cancellationToken)
	{
		IReadOnlyList<string> owners = await NamesAsync(conflict.OtherOwners, cancellationToken);

		DialogRequest request = new()
		{
			Title = "File already exists",
			Message = Describe(conflict, owners),
			CheckBoxText = "Apply to all conflicts in this install",
			Buttons = [new DialogButtonSpec("Overwrite", DialogButtonKind.Danger), new DialogButtonSpec("Cancel install", DialogButtonKind.Primary)],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await AskAsync(request, cancellationToken);

		return outcome.ButtonIndex == 0
			? new InstallConflictAnswer { Choice = InstallConflictChoice.Overwrite, ApplyToAll = outcome.IsChecked }
			: new InstallConflictAnswer { Choice = InstallConflictChoice.Cancel };
	}

	public async Task<RemovalConflictAnswer> ResolveRemovalConflictAsync(RemovalConflict conflict, CancellationToken cancellationToken)
	{
		string mod = (await NamesAsync([conflict.ModSlug], cancellationToken))[0];

		DialogRequest request = new()
		{
			Title = "Edited file found",
			Message = $"'{conflict.RelativePath}' has been changed since {mod} installed it. Delete it or keep it?",
			CheckBoxText = "Apply to all edited files in this uninstall",
			Buttons = [new DialogButtonSpec("Keep", DialogButtonKind.Primary), new DialogButtonSpec("Delete", DialogButtonKind.Danger)],
			CancelIndex = 0,
		};

		DialogOutcome outcome = await AskAsync(request, cancellationToken);

		return new RemovalConflictAnswer
		{
			Choice = outcome.ButtonIndex == 1 ? RemovalConflictChoice.Delete : RemovalConflictChoice.Keep,
			ApplyToAll = outcome.IsChecked,
		};
	}

	public async Task<DependencyInstallChoice> ResolveDependencyInstallAsync(DependencyInstallRequest request, CancellationToken cancellationToken)
	{
		int count = request.Dependencies.Count;

		DialogRequest dialog = new()
		{
			Title = count == 1 ? "Install 1 more mod?" : $"Install {count} more mods?",
			Message = $"{request.ModName} needs these mods, which are not installed:",
			Lines = request.Dependencies.Select(dependency => dependency.Name).ToList(),
			Buttons = [new DialogButtonSpec("Install all", DialogButtonKind.Primary), new DialogButtonSpec("Cancel")],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await AskAsync(dialog, cancellationToken);

		return outcome.ButtonIndex == 0 ? DependencyInstallChoice.Install : DependencyInstallChoice.Cancel;
	}

	public async Task<DependentRemovalChoice> ResolveDependentRemovalAsync(DependentRemovalRequest request, CancellationToken cancellationToken)
	{
		string mod = (await NamesAsync([request.ModSlug], cancellationToken))[0];
		IReadOnlyList<string> dependents = await NamesAsync(request.Dependents, cancellationToken);

		DialogRequest dialog = new()
		{
			Title = $"Other mods need {mod}",
			Message = "These installed mods depend on it, and may stop working if it is removed:",
			Lines = dependents,
			Buttons = [new DialogButtonSpec("Remove anyway", DialogButtonKind.Danger), new DialogButtonSpec("Cancel", DialogButtonKind.Primary)],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await AskAsync(dialog, cancellationToken);

		return outcome.ButtonIndex == 0 ? DependentRemovalChoice.Remove : DependentRemovalChoice.Cancel;
	}

	public async Task<WebInstallChoice> ResolveWebInstallAsync(WebInstallRequest request, CancellationToken cancellationToken)
	{
		string authors = request.Authors.Count > 0 ? $" by {string.Join(", ", request.Authors)}" : string.Empty;
		string installed = request.InstalledVersion is null ? string.Empty : $" Version {request.InstalledVersion} is installed already.";

		DialogRequest dialog = new()
		{
			Title = "Install from the website?",
			Message = $"The website asked to install {request.ModName} {request.Version}{authors}.{installed}",
			Buttons = [new DialogButtonSpec("Install", DialogButtonKind.Primary), new DialogButtonSpec("Cancel")],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await AskAsync(dialog, cancellationToken);

		return outcome.ButtonIndex == 0 ? WebInstallChoice.Install : WebInstallChoice.Cancel;
	}

	public async Task<SetupRequiredChoice> ResolveSetupRequiredAsync(SetupRequiredRequest request, CancellationToken cancellationToken)
	{
		DialogRequest dialog = new()
		{
			Title = "Set the game up first?",
			Message = $"{request.ModName} cannot be installed yet, because {Describe(request.State)}",
			Buttons = [new DialogButtonSpec("Set up and install", DialogButtonKind.Primary), new DialogButtonSpec("Cancel")],
			CancelIndex = 1,
		};

		DialogOutcome outcome = await AskAsync(dialog, cancellationToken);

		return outcome.ButtonIndex == 0 ? SetupRequiredChoice.SetUp : SetupRequiredChoice.Cancel;
	}

	private static string Describe(InstallConflict conflict, IReadOnlyList<string> owners)
	{
		return conflict.Kind switch
		{
			InstallConflictKind.Untracked => $"'{conflict.RelativePath}' already exists, and this client did not install it.",
			InstallConflictKind.OwnedByOtherMod => $"'{conflict.RelativePath}' belongs to {string.Join(", ", owners)} and differs from the version this mod ships.",
			_ => $"'{conflict.RelativePath}' has been edited since it was installed.",
		};
	}

	private static string Describe(SetupState state)
	{
		return state switch
		{
			SetupState.NotSetUp => "the mod loader is not installed in the game yet.",
			SetupState.NeedsRepatch => "the game has been updated and needs patching again.",
			SetupState.LoaderIncomplete => "some mod loader files are missing or have been changed.",
			_ => "the game is not ready for mods.",
		};
	}

	// Core identifies installed mods by slug, which means nothing to a user, so each one is swapped for its name.
	private async Task<IReadOnlyList<string>> NamesAsync(IReadOnlyList<string> slugs, CancellationToken cancellationToken)
	{
		List<string> names = new();

		foreach (string slug in slugs)
		{
			names.Add(_store.GetInstalledMod(slug)?.Name ?? await ListedNameAsync(slug, cancellationToken) ?? slug);
		}

		return names;
	}

	// Only needed for a mod installed before names were saved. Returns null if the workshop cannot supply the name.
	private async Task<string?> ListedNameAsync(string slug, CancellationToken cancellationToken)
	{
		try
		{
			IReadOnlyList<ManifestModDto> listings = await _catalog.GetModsAsync(cancellationToken: cancellationToken);

			return listings.FirstOrDefault(listing => string.Equals(listing.Slug, slug, StringComparison.OrdinalIgnoreCase))?.Name;
		}
		catch (Exception ex) when (ex is HttpRequestException or WorkshopApiException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
		{
			return null;
		}
	}

	private Task<DialogOutcome> AskAsync(DialogRequest request, CancellationToken cancellationToken)
	{
		TaskCompletionSource<DialogOutcome> result = new(TaskCreationOptions.RunContinuationsAsynchronously);

		// Core may ask from any thread, but the dialog host belongs to the UI thread.
		Dispatcher.UIThread.Post(async () =>
		{
			try
			{
				result.SetResult(await _dialogs.ShowAsync(request, cancellationToken));
			}
			catch (OperationCanceledException)
			{
				result.SetCanceled(cancellationToken);
			}
			catch (Exception ex)
			{
				result.SetException(ex);
			}
		});

		return result.Task;
	}
}
