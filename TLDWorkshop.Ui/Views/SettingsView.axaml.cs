using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using TLDWorkshop.Ui.ViewModels;

namespace TLDWorkshop.Ui.Views;

public partial class SettingsView : UserControl
{
	public SettingsView()
	{
		InitializeComponent();
	}

	// Handled here because the launcher belongs to the window the view is in.
	private async void OnOpenDataFolder(object? sender, RoutedEventArgs e)
	{
		if (DataContext is SettingsViewModel settings && TopLevel.GetTopLevel(this) is { } window)
		{
			await window.Launcher.LaunchDirectoryInfoAsync(Directory.CreateDirectory(settings.DataFolder));
		}
	}
}
