using Avalonia.Controls;
using Avalonia.Input;
using TLDWorkshop.Ui.ViewModels;

namespace TLDWorkshop.Ui.Views;

public partial class MainWindow : Window
{
	public MainWindow()
	{
		InitializeComponent();
	}

	// Escape gives the open dialog its safe answer, which is what a person expects from it.
	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.Key == Key.Escape && DataContext is MainViewModel main && main.Dialogs.Current is not null)
		{
			main.Dialogs.Current.Cancel();
			e.Handled = true;

			return;
		}

		if (e.Key == Key.Escape && DataContext is MainViewModel { Browse.IsDetailsOpen: true } open)
		{
			open.Browse.CloseDetails();
			e.Handled = true;

			return;
		}

		base.OnKeyDown(e);
	}

	// Closing in the middle of an operation could leave the game half patched or a mod half installed, so the window refuses until it is done.
	protected override void OnClosing(WindowClosingEventArgs e)
	{
		if (DataContext is MainViewModel main && main.Operations.IsRunning)
		{
			e.Cancel = true;
		}

		base.OnClosing(e);
	}
}
