using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using TLDWorkshop.Ui.ViewModels;

namespace TLDWorkshop.Ui.Views;

public partial class MainWindow : Window
{
	public MainWindow()
	{
		InitializeComponent();

		AddHandler(DragDrop.DragEnterEvent, OnDragOver);
		AddHandler(DragDrop.DragOverEvent, OnDragOver);
		AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
		AddHandler(DragDrop.DropEvent, OnDrop);
	}

	// An open dialog has to be answered first.
	private void OnDragOver(object? sender, DragEventArgs e)
	{
		bool accepts = DataContext is MainViewModel { Dialogs.IsOpen: false } && e.DataTransfer.Contains(DataFormat.File);

		e.DragEffects = accepts ? DragDropEffects.Copy : DragDropEffects.None;
		e.Handled = true;

		if (DataContext is MainViewModel main)
		{
			main.IsDraggingFiles = accepts;
		}
	}

	private void OnDragLeave(object? sender, DragEventArgs e)
	{
		// This is also raised when the drag moves between two controls inside the window.
		if (DataContext is MainViewModel main && !new Rect(ClientSize).Deflate(1).Contains(e.GetPosition(this)))
		{
			main.IsDraggingFiles = false;
		}
	}

	private void OnDrop(object? sender, DragEventArgs e)
	{
		e.Handled = true;

		if (DataContext is not MainViewModel main)
		{
			return;
		}

		main.IsDraggingFiles = false;

		List<string> paths = e.DataTransfer.TryGetFiles()?
			.Select(item => item.TryGetLocalPath())
			.OfType<string>()
			.ToList() ?? [];

		if (!main.Dialogs.IsOpen && paths.Count > 0)
		{
			Activate();
			_ = main.InstallFilesAsync(paths);
		}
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
