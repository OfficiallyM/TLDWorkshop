using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Core.Setup;

namespace TLDWorkshop.Core;

public static class ServiceCollectionExtensions
{
	// Everything except IConflictResolver is registered here, because only the host knows how to ask its user a question.
	public static IServiceCollection AddWorkshopCore(this IServiceCollection services, ClientPaths paths, Uri backendUrl)
	{
		services.AddSingleton(paths);
		services.AddSingleton(_ => new HttpClient { BaseAddress = backendUrl });
		services.AddSingleton<IWorkshopApiClient>(provider => new WorkshopApiClient(provider.GetRequiredService<HttpClient>()));

		services.AddSingleton<IInstallStore>(_ =>
		{
			paths.EnsureDataFolder();

			return new SqliteInstallStore(paths.StateDatabase);
		});

		services.AddSingleton<ISettingsService>(_ => new SettingsService(new JsonSettingsStore(paths.SettingsFile)));

		services.AddSingleton<IGameLocator, SteamGameLocator>();
		services.AddSingleton<IGamePatchInspector, GamePatchInspector>();
		services.AddSingleton<IGamePatcher>(provider => new GamePatcher(provider.GetRequiredService<IGamePatchInspector>(), paths.BackupFolder));

		// Resolving this is what needs the game on Linux, so commands that never install anything can run without it.
		services.AddSingleton<IModInstaller>(provider => new ModInstaller(
			provider.GetRequiredService<IWorkshopApiClient>(),
			provider.GetRequiredService<IInstallStore>(),
			provider.GetRequiredService<IConflictResolver>(),
			RequireModsFolder(paths, provider.GetRequiredService<IGameLocator>().Locate()?.InstallDirectory)));

		services.AddSingleton<ISetupService>(provider =>
		{
			IWorkshopApiClient api = provider.GetRequiredService<IWorkshopApiClient>();
			IInstallStore store = provider.GetRequiredService<IInstallStore>();
			IConflictResolver resolver = provider.GetRequiredService<IConflictResolver>();

			return new SetupService(
				store,
				resolver,
				provider.GetRequiredService<IGameLocator>(),
				provider.GetRequiredService<IGamePatchInspector>(),
				provider.GetRequiredService<IGamePatcher>(),
				provider.GetRequiredService<ISettingsService>(),
				gameFolder => new LoaderInstaller(api, store, resolver, gameFolder, RequireModsFolder(paths, gameFolder)));
		});

		return services;
	}

	private static string RequireModsFolder(ClientPaths paths, string? gameDirectory)
	{
		return paths.ModsFolder(gameDirectory)
			?? throw new SetupBlockedException(SetupState.GameNotFound, "Could not find The Long Drive in any Steam library, and its mods folder cannot be worked out without it.");
	}
}
