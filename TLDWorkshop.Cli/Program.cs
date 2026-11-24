using TLDWorkshop.Cli;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Setup;
using TLDWorkshop.Core.Settings;

// Throwaway test harness for exercising Core, the real command structure comes later.
Uri baseUrl = BackendDefaults.Resolve();
ClientPaths paths = ClientPaths.ForCurrentUser();

paths.EnsureDataFolder();

using HttpClient http = new() { BaseAddress = baseUrl };
IWorkshopApiClient api = new WorkshopApiClient(http);
IInstallStore store = new SqliteInstallStore(paths.StateDatabase);
IConflictResolver resolver = new ConsoleConflictResolver();
ISettingsService settings = new SettingsService(new JsonSettingsStore(paths.SettingsFile));

IGameLocator locator = new SteamGameLocator();
IGamePatchInspector inspector = new GamePatchInspector();
IGamePatcher patcher = new GamePatcher(inspector, paths.BackupFolder);
ISetupService setup = new SetupService(store, resolver, locator, inspector, patcher, settings, gameFolder => new LoaderInstaller(api, store, resolver, gameFolder, RequireModsFolder(gameFolder)));

// Created on first use, because on Linux the mods folder cannot be worked out until the game has been found.
IModInstaller? installerInstance = null;

if (args.Length == 0)
{
	PrintUsage();
	return 1;
}

try
{
	switch (args[0].ToLowerInvariant())
	{
		case "list":
			return await ListAsync();

		case "info" when args.Length >= 2:
			return await InfoAsync(args[1]);

		case "versions" when args.Length >= 2:
			return await VersionsAsync(args[1]);

		case "download" when args.Length >= 2:
			return await DownloadAsync(args[1], args.Length >= 3 ? args[2] : null);

		case "install" when args.Length >= 2:
			return await InstallAsync(args[1], args.Length >= 3 ? args[2] : null);

		case "uninstall" when args.Length >= 2:
			return await UninstallAsync(args[1]);

		case "installed":
			return ListInstalled();

		case "status":
			return await StatusAsync(args.Contains("--verbose"), args.Contains("--check-updates"));

		case "setup":
		case "repair":
		case "repatch":
		case "remove":
			return await SetupAsync(args[0].ToLowerInvariant());

		case "config":
			return ConfigCommands.Run(settings, args.Skip(1).ToArray());

		case "loader":
			return await LoaderAsync(args.Length >= 2 ? args[1] : "status");

		default:
			PrintUsage();
			return 1;
	}
}
catch (ModNotFoundException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 1;
}
catch (InstallCancelledException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 1;
}
catch (UninstallCancelledException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 1;
}
catch (DependencyResolutionException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 1;
}
catch (PartialInstallException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 6;
}
catch (SetupBlockedException ex)
{
	Console.Error.WriteLine(ex.Message);

	return ex.State switch
	{
		SetupState.UnsupportedBranch => 8,
		SetupState.IncompatibleGame => 7,
		_ => 1,
	};
}
catch (SetupPartialException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 6;
}
catch (SetupCancelledException ex)
{
	Console.Error.WriteLine(ex.Message);
	return 1;
}
catch (GamePatchException ex)
{
	Console.Error.WriteLine(ex.Message);

	if (ex.InnerException is not null)
	{
		Console.Error.WriteLine($"  {ex.InnerException.Message}");
	}

	return 7;
}
catch (Exception ex) when (ex is IOException or BadImageFormatException)
{
	Console.Error.WriteLine($"Could not read or write the game files: {ex.Message}");
	return 1;
}
catch (WorkshopApiException ex)
{
	Console.Error.WriteLine($"API error: {ex.Message}");
	return 2;
}
catch (DownloadVerificationException ex)
{
	Console.Error.WriteLine($"Verification failed: {ex.Message}");
	return 3;
}
catch (HttpRequestException ex)
{
	Console.Error.WriteLine($"Could not reach {baseUrl}: {ex.Message}");
	return 4;
}
catch (InvalidDataException ex)
{
	Console.Error.WriteLine($"Bad package: {ex.Message}");
	return 5;
}

string RequireModsFolder(string? gameFolder)
{
	return paths.ModsFolder(gameFolder)
		?? throw new SetupBlockedException(SetupState.GameNotFound, "Could not find The Long Drive in any Steam library, and its mods folder cannot be worked out without it.");
}

string CurrentModsFolder()
{
	return RequireModsFolder(locator.Locate()?.InstallDirectory);
}

IModInstaller GetInstaller()
{
	installerInstance ??= new ModInstaller(api, store, resolver, CurrentModsFolder());

	return installerInstance;
}

async Task<int> ListAsync()
{
	ManifestDto manifest = await api.GetManifestAsync();

	foreach (ManifestModDto mod in manifest.Mods)
	{
		Console.WriteLine($"{mod.Slug,-30} {mod.Name,-35} {mod.Version.Version} ({mod.Version.Type})");
	}

	Console.WriteLine($"{manifest.Mods.Count} mods.");
	return 0;
}

async Task<int> InfoAsync(string slug)
{
	ModDetailsDto? mod = await api.GetModAsync(slug);

	if (mod is null)
	{
		Console.Error.WriteLine($"No mod with slug '{slug}'.");
		return 1;
	}

	Console.WriteLine($"{mod.Name} ({mod.Slug})");
	Console.WriteLine($"Authors:      {string.Join(", ", mod.Authors)}");
	Console.WriteLine($"Category:     {mod.Category ?? "none"}");
	Console.WriteLine($"Version:      {mod.Version.Version} ({mod.Version.Type}, {mod.Version.Date}), {mod.VersionCount} total");
	Console.WriteLine($"File:         {mod.Version.File.Name} [{mod.Version.File.PackageType}] {mod.Version.File.Size} bytes");
	Console.WriteLine($"Dependencies: {(mod.Dependencies.Count == 0 ? "none" : string.Join(", ", mod.Dependencies.Select(d => d.Slug)))}");
	Console.WriteLine(mod.Description);
	return 0;
}

async Task<int> VersionsAsync(string slug)
{
	ModVersionsDto? versions = await api.GetModVersionsAsync(slug);

	if (versions is null)
	{
		Console.Error.WriteLine($"No mod with slug '{slug}'.");
		return 1;
	}

	foreach (VersionDto version in versions.Versions)
	{
		string marker = version.Version == versions.RecommendedVersion ? " *" : string.Empty;
		Console.WriteLine($"{version.Version,-12} {version.Type,-6} {version.Date}{marker}");
	}

	return 0;
}

async Task<int> DownloadAsync(string slug, string? requestedVersion)
{
	VersionDto? version;

	if (requestedVersion is null)
	{
		ModDetailsDto? mod = await api.GetModAsync(slug);
		version = mod?.Version;
	}
	else
	{
		ModVersionsDto? versions = await api.GetModVersionsAsync(slug);
		version = versions?.Versions.FirstOrDefault(v => string.Equals(v.Version, requestedVersion, StringComparison.OrdinalIgnoreCase));
	}

	if (version is null)
	{
		Console.Error.WriteLine($"Could not find '{slug}' {requestedVersion ?? "(current version)"}.");
		return 1;
	}

	string destination = Path.Combine("downloads", version.File.Name);
	Console.WriteLine($"Downloading {version.File.Name} ({version.Version})...");

	await api.DownloadFileAsync(version.File, destination, new ConsoleProgress());

	Console.WriteLine($"Saved and verified: {Path.GetFullPath(destination)}");
	return 0;
}

async Task<int> InstallAsync(string slug, string? version)
{
	Console.WriteLine($"Installing {slug} {version ?? "(current version)"} into {CurrentModsFolder()}");

	InstallResult result = await GetInstaller().InstallAsync(slug, version, new ConsoleProgress());

	foreach (InstalledMod dependency in result.Dependencies)
	{
		Console.WriteLine($"Installed dependency {dependency.Slug} {dependency.Version}.");
	}

	Console.WriteLine($"Installed {result.Mod.Slug} {result.Mod.Version}.");
	return 0;
}

async Task<int> UninstallAsync(string slug)
{
	bool removed = await GetInstaller().UninstallAsync(slug);

	Console.WriteLine(removed ? $"Uninstalled {slug}." : $"{slug} is not installed.");
	return removed ? 0 : 1;
}

int ListInstalled()
{
	IReadOnlyList<InstalledMod> mods = GetInstaller().GetInstalledMods();

	foreach (InstalledMod mod in mods)
	{
		string marker = mod.IsDependency ? "  (dependency)" : string.Empty;
		Console.WriteLine($"{mod.Slug,-30} {mod.Version,-12} {mod.PackageType,-4} {mod.InstalledAt.LocalDateTime}{marker}");
	}

	Console.WriteLine($"{mods.Count} installed in {CurrentModsFolder()}.");
	return 0;
}

async Task<int> StatusAsync(bool verbose, bool checkUpdates)
{
	SetupStatus status = await setup.GetStatusAsync();

	GameCommands.Print(status, verbose);

	if (checkUpdates)
	{
		Console.WriteLine($"Update:  {(await setup.IsLoaderUpdateAvailableAsync() ? "a newer loader release is available" : "the loader matches the backend")}");
	}

	return status.State == SetupState.GameNotFound ? 1 : 0;
}

async Task<int> SetupAsync(string action)
{
	// The game's assembly is not a file this client owns, so it asks first unless it has been told not to.
	bool confirmGameEdit = !(args.Contains("--yes") || args.Contains("-y"));
	ConsoleProgress progress = new();

	SetupStatus status = action switch
	{
		"setup" => await setup.SetUpAsync(confirmGameEdit, progress),
		"repair" => await setup.RepairAsync(confirmGameEdit, progress),
		"repatch" when args.Contains("--auto") => await setup.ApplyAutoRepatchAsync(progress),
		"repatch" => await setup.RepatchAsync(confirmGameEdit, progress),
		_ => await setup.RemoveAsync(confirmGameEdit, progress),
	};

	GameCommands.Print(status, verbose: false);
	return 0;
}

async Task<int> LoaderAsync(string subcommand)
{
	GameInstall? game = locator.Locate();

	if (game is null)
	{
		Console.Error.WriteLine("Could not find The Long Drive in any Steam library.");
		return 1;
	}

	switch (subcommand.ToLowerInvariant())
	{
		case "status":
			foreach (LoaderRoot root in Enum.GetValues<LoaderRoot>())
			{
				LoaderPackageInfo? info = await api.GetLoaderPackageInfoAsync(root);
				InstalledMod? local = store.GetInstalledMod(LoaderSlugs.For(root));

				Console.WriteLine($"{root,-5} installed: {ShortHash(local?.Version),-14} backend: {ShortHash(info?.Hash)}");
			}

			Console.WriteLine($"Game folder: {game.InstallDirectory}");
			Console.WriteLine($"Mods folder: {RequireModsFolder(game.InstallDirectory)}");
			return 0;

		case "install":
			LoaderInstallResult result = await new LoaderInstaller(api, store, resolver, game.InstallDirectory, RequireModsFolder(game.InstallDirectory)).InstallAsync(new ConsoleProgress());

			foreach (LoaderRootResult entry in result.Roots)
			{
				Console.WriteLine($"{entry.Root}: {entry.Outcome}");
			}

			return 0;

		default:
			PrintUsage();
			return 1;
	}
}

void PrintUsage()
{
	Console.WriteLine("Usage: tldw <command>");
	Console.WriteLine("  list");
	Console.WriteLine("  info <slug>");
	Console.WriteLine("  versions <slug>");
	Console.WriteLine("  download <slug> [version]");
	Console.WriteLine("  install <slug> [version]");
	Console.WriteLine("  uninstall <slug>");
	Console.WriteLine("  installed");
	Console.WriteLine("  status [--verbose] [--check-updates]");
	Console.WriteLine("  setup [--yes|-y]     install or update the loader, then patch the game");
	Console.WriteLine("  repair [--yes|-y]    like setup, and also re-checks the loader files against their hashes");
	Console.WriteLine("  repatch [--yes|-y]   patch the game only, for example after a game update");
	Console.WriteLine("  repatch --auto       the same, but only if the autoRepatch setting is on and the patch was undone");
	Console.WriteLine("  remove [--yes|-y]    unpatch the game, then remove the loader files");
	Console.WriteLine("  config [list|get <key>|set <key> <value>|reset <key>]");
	Console.WriteLine("  loader [status|install]");
	Console.WriteLine($"Backend: {baseUrl} (override with {BackendDefaults.UrlOverrideVariable})");
	Console.WriteLine($"Data:    {paths.DataFolder}");
	Console.WriteLine($"Mods:    {paths.ModsFolder(locator.Locate()?.InstallDirectory) ?? "needs the game to be found first"}");
	Console.WriteLine($"Game:    {locator.Locate()?.InstallDirectory ?? "not found"}");
}

string ShortHash(string? hash)
{
	return hash is null ? "none" : hash[..Math.Min(12, hash.Length)];
}

// Progress<T> posts to the thread pool, which can print updates out of order or after the download ends, so this reports synchronously.
internal sealed class ConsoleProgress : IProgress<DownloadProgress>, IProgress<OperationProgress>
{
	private string? _lastHeader;

	public void Report(DownloadProgress value)
	{
		Console.Write($"\r{value.Fraction:P0} ({value.BytesReceived:N0} / {value.TotalBytes:N0} bytes)   ");

		// Ends the line once the file is complete so the next message, or the next download, starts cleanly.
		if (value.BytesReceived >= value.TotalBytes)
		{
			Console.WriteLine();
		}
	}

	public void Report(OperationProgress value)
	{
		string header = $"[{value.Step}/{value.StepCount}] {value.Label}";

		// The same step reports again for every chunk of its download, and the header should only be printed once.
		if (header != _lastHeader)
		{
			Console.WriteLine(header);
			_lastHeader = header;
		}

		if (value.Download is DownloadProgress download)
		{
			Report(download);
		}
	}
}

internal sealed class ConsoleConflictResolver : IConflictResolver
{
	public Task<InstallConflictAnswer> ResolveInstallConflictAsync(InstallConflict conflict, CancellationToken cancellationToken)
	{
		Console.WriteLine();
		Console.WriteLine(Describe(conflict));
		Console.Write("  [o]verwrite, overwrite [a]ll, or [c]ancel the install? ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		InstallConflictAnswer answer = Console.ReadLine()?.Trim().ToLowerInvariant() switch
		{
			"o" => new InstallConflictAnswer { Choice = InstallConflictChoice.Overwrite },
			"a" => new InstallConflictAnswer { Choice = InstallConflictChoice.Overwrite, ApplyToAll = true },
			_ => new InstallConflictAnswer { Choice = InstallConflictChoice.Cancel },
		};

		return Task.FromResult(answer);
	}

	public Task<RemovalConflictAnswer> ResolveRemovalConflictAsync(RemovalConflict conflict, CancellationToken cancellationToken)
	{
		Console.WriteLine();
		Console.WriteLine($"'{conflict.RelativePath}' has been changed since {conflict.ModSlug} installed it.");
		Console.Write("  [d]elete, [k]eep, [da] delete all, or [ka] keep all? ");

		// Anything unrecognised, or no input at all, keeps the file because that is the safe answer.
		RemovalConflictAnswer answer = Console.ReadLine()?.Trim().ToLowerInvariant() switch
		{
			"d" => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Delete },
			"da" => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Delete, ApplyToAll = true },
			"ka" => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Keep, ApplyToAll = true },
			_ => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Keep },
		};

		return Task.FromResult(answer);
	}

	public Task<DependencyInstallChoice> ResolveDependencyInstallAsync(DependencyInstallRequest request, CancellationToken cancellationToken)
	{
		Console.WriteLine();
		Console.WriteLine($"{request.ModName} needs {request.Dependencies.Count} other mod(s) that are not installed:");

		foreach (DependencyDto dependency in request.Dependencies)
		{
			Console.WriteLine($"  {dependency.Name} ({dependency.Slug})");
		}

		Console.Write("  [i]nstall them all, or [c]ancel? ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		DependencyInstallChoice choice = Console.ReadLine()?.Trim().ToLowerInvariant() == "i"
			? DependencyInstallChoice.Install
			: DependencyInstallChoice.Cancel;

		return Task.FromResult(choice);
	}

	public Task<DependentRemovalChoice> ResolveDependentRemovalAsync(DependentRemovalRequest request, CancellationToken cancellationToken)
	{
		Console.WriteLine();
		Console.WriteLine($"These installed mods depend on {request.ModSlug}: {string.Join(", ", request.Dependents)}");
		Console.Write("  [r]emove it anyway, or [c]ancel? ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		DependentRemovalChoice choice = Console.ReadLine()?.Trim().ToLowerInvariant() == "r"
			? DependentRemovalChoice.Remove
			: DependentRemovalChoice.Cancel;

		return Task.FromResult(choice);
	}

	public Task<GameEditChoice> ResolveGameEditAsync(GameEditRequest request, CancellationToken cancellationToken)
	{
		Console.WriteLine();
		Console.WriteLine($"This will {(request.Kind == GameEditKind.Patch ? "patch" : "unpatch")} '{request.AssemblyPath}'.");
		Console.Write("  Continue? [y/N] ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		GameEditChoice choice = Console.ReadLine()?.Trim().ToLowerInvariant() == "y"
			? GameEditChoice.Continue
			: GameEditChoice.Cancel;

		return Task.FromResult(choice);
	}

	private static string Describe(InstallConflict conflict)
	{
		return conflict.Kind switch
		{
			InstallConflictKind.Untracked => $"'{conflict.RelativePath}' already exists and was not installed by this client.",
			InstallConflictKind.OwnedByOtherMod => $"'{conflict.RelativePath}' belongs to {string.Join(", ", conflict.OtherOwners)}.",
			InstallConflictKind.ModifiedSinceInstall => $"'{conflict.RelativePath}' has been changed since it was installed.",
			_ => $"'{conflict.RelativePath}' conflicts with an existing file.",
		};
	}
}
