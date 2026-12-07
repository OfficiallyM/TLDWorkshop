using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Ui.Services;
using TLDWorkshop.Ui.ViewModels;
using TLDWorkshop.Ui.Views;

namespace TLDWorkshop.Ui;

public partial class App : Application
{
	private ServiceProvider? _services;

	public override void Initialize()
	{
		AvaloniaXamlLoader.Load(this);
	}

	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
		{
			ServiceCollection services = new();

			services.AddSingleton<DialogHostViewModel>();
			services.AddSingleton<IUserPrompter, UiPrompter>();
			services.AddSingleton<OperationRunner>();
			services.AddSingleton<GameViewModel>();

			// The installer needs the game to be found, so it is resolved when an action needs it and not when the screen is built.
			services.AddSingleton<Func<IModInstaller>>(provider => () => provider.GetRequiredService<IModInstaller>());
			services.AddSingleton<ThumbnailLoader>();
			services.AddSingleton<InstalledViewModel>();
			services.AddSingleton<BrowseViewModel>();
			services.AddSingleton<SettingsViewModel>();
			services.AddSingleton<MainViewModel>();
			services.AddWorkshopCore(ClientPaths.ForCurrentUser(), BackendDefaults.Resolve());

			_services = services.BuildServiceProvider();

			MainViewModel main = _services.GetRequiredService<MainViewModel>();

			ThemeApplier.Apply(_services.GetRequiredService<ISettingsService>().Get(SettingDefinitions.PreferredTheme));

			desktop.MainWindow = new MainWindow { DataContext = main };
			desktop.Exit += OnExit;

			main.Game.RefreshCommand.Execute(null);

			// Loaded at startup too, so mods already in the folder are taken over before an install can run into them.
			_services.GetRequiredService<InstalledViewModel>().OnShown();
		}

		base.OnFrameworkInitializationCompleted();
	}

	private void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
	{
		// Disposed asynchronously because some services only support that, and a plain Dispose would throw for them.
		_services?.DisposeAsync().AsTask().GetAwaiter().GetResult();
	}
}
