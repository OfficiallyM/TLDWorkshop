using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Diagnostics;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Updates;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

// Shared by the sidebar and the settings screen, so both show the same answer.
public sealed partial class UpdateViewModel : ObservableObject
{
	private readonly IUpdateService _updates;
	private readonly OperationRunner _operations;

	private ClientUpdate? _update;

	public UpdateViewModel(IUpdateService updates, OperationRunner operations)
	{
		_updates = updates;
		_operations = operations;

		StatusText = updates.IsSupported
			? "TLDWorkshop looks for a new version each time it starts."
			: "This copy was not set up by the installer, so it cannot update itself.";
	}

	public bool IsSupported => _updates.IsSupported;

	[ObservableProperty]
	public partial string StatusText { get; set; }

	[ObservableProperty]
	public partial bool IsAvailable { get; set; }

	[ObservableProperty]
	public partial string InstallText { get; set; } = string.Empty;

	[RelayCommand]
	public async Task CheckAsync()
	{
		if (!IsSupported)
		{
			return;
		}

		StatusText = "Checking for updates...";

		try
		{
			_update = await _updates.CheckAsync();
		}
		catch (UpdateException ex)
		{
			// Shown only on the settings screen, because being offline at startup is not worth interrupting anyone for.
			StatusText = FailureClassifier.Classify(ex).Message;
			return;
		}

		IsAvailable = _update is not null;
		InstallText = _update is null ? string.Empty : $"Update to v{_update.Version}";
		StatusText = _update is null ? "You have the newest version." : $"Version {_update.Version} is available.";
	}

	[RelayCommand]
	private async Task InstallAsync()
	{
		if (_update is not { } update)
		{
			return;
		}

		bool downloaded = await _operations.RunAsync("Downloading the update", "Restarting", (progress, cancellationToken) =>
		{
			Progress<int> percent = new(value => progress.Report(new OperationProgress
			{
				Label = "Downloading the update",
				Download = new DownloadProgress(update.Size * value / 100, update.Size),
			}));

			return _updates.DownloadAsync(update, percent, cancellationToken);
		});

		if (downloaded && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
		{
			_updates.ApplyOnExit(update, restart: true);
			desktop.Shutdown();
		}
	}
}
