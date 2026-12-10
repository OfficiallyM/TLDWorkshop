using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Links;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Ui.Dialogs;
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
			services.AddSingleton<UpdateViewModel>();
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

			MainWindow window = new() { DataContext = main };
			desktop.MainWindow = window;
			desktop.Exit += OnExit;

			main.Game.RefreshCommand.Execute(null);

			// Posted so that it starts once the UI thread is running.
			Dispatcher.UIThread.Post(() => _ = StartAsync(_services, window));
		}

		base.OnFrameworkInitializationCompleted();
	}

	private static async Task StartAsync(IServiceProvider services, Window window)
	{
		// Without the relay two instances could write the same files at once, so this one says why and closes.
		if (Program.StartupError is not null)
		{
			DialogRequest request = new()
			{
				Title = "TLDWorkshop is already busy",
				Message = "Another TLDWorkshop window or command is still open. Close it, then try again.",
				Buttons = [new DialogButtonSpec("Close", DialogButtonKind.Primary)],
				CancelIndex = 0,
			};

			await services.GetRequiredService<DialogHostViewModel>().ShowAsync(request, CancellationToken.None);
			window.Close();

			return;
		}

		ILinkRelay? relay = Program.Relay;

		if (relay is not null)
		{
			relay.ActivationRequested += (_, _) => Dispatcher.UIThread.Post(() => BringToFront(window));
		}

		// Not awaited, so a slow connection never delays an install link.
		_ = services.GetRequiredService<UpdateViewModel>().CheckAsync();

		// Loaded at startup too, so mods already in the folder are taken over before an install can run into them.
		await services.GetRequiredService<InstalledViewModel>().LoadAtStartupAsync();

		if (relay is not null)
		{
			LinkListener links = new(
				relay,
				services.GetRequiredService<IInstallLinkHandler>(),
				services.GetRequiredService<OperationRunner>(),
				services.GetRequiredService<MainViewModel>());

			await links.RunAsync(Program.StartupLink, () => BringToFront(window));
		}
	}

	private static void BringToFront(Window window)
	{
		if (window.WindowState == WindowState.Minimized)
		{
			window.WindowState = WindowState.Normal;
		}

		// Windows often refuses to let a background program take focus, and being topmost for a moment still raises the window.
		window.Topmost = true;
		window.Activate();
		window.Topmost = false;
	}

	private void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
	{
		// Disposed asynchronously because some services only support that, and a plain Dispose would throw for them.
		_services?.DisposeAsync().AsTask().GetAwaiter().GetResult();
	}
}
