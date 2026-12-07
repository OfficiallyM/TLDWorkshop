using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Core.Diagnostics;
using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Setup;
using TLDWorkshop.Ui.Dialogs;
using TLDWorkshop.Ui.ViewModels;

namespace TLDWorkshop.Ui.Services;

// Every action that changes the game or the mods goes through here, so only one runs at a time and the status bar always shows it.
public sealed partial class OperationRunner : ObservableObject
{
	private readonly DialogHostViewModel _dialogs;
	private readonly SemaphoreSlim _gate = new(1, 1);

	private CancellationTokenSource? _cancellation;

	public OperationRunner(DialogHostViewModel dialogs)
	{
		_dialogs = dialogs;
	}

	[ObservableProperty]
	public partial bool IsRunning { get; set; }

	[ObservableProperty]
	public partial string StatusText { get; set; } = "Ready";

	[ObservableProperty]
	public partial string StepText { get; set; } = string.Empty;

	[ObservableProperty]
	public partial double Fraction { get; set; }

	[ObservableProperty]
	public partial bool IsIndeterminate { get; set; } = true;

	// Has to be called on the UI thread. A call made while another operation runs waits for its turn.
	// Returns whether the work finished, and a failure has already been shown to the user by the time it returns.
	public async Task<bool> RunAsync(string runningText, string finishedText, Func<IProgress<OperationProgress>, CancellationToken, Task> work)
	{
		await _gate.WaitAsync();

		CancellationTokenSource cancellation = new();

		try
		{
			_cancellation = cancellation;
			IsRunning = true;
			StatusText = runningText;
			StepText = string.Empty;
			Fraction = 0;
			IsIndeterminate = true;

			// Created here so reports are posted back to the UI thread.
			Progress<OperationProgress> progress = new(Report);

			// The work goes to the thread pool so that file hashing and patching never freeze the window.
			await Task.Run(() => work(progress, cancellation.Token));

			StatusText = finishedText;

			return true;
		}
		catch (Exception ex)
		{
			await HandleFailureAsync(ex);

			return false;
		}
		finally
		{
			_cancellation = null;
			cancellation.Dispose();
			IsRunning = false;
			_gate.Release();
		}
	}

	[RelayCommand]
	private void Cancel()
	{
		_cancellation?.Cancel();
	}

	private void Report(OperationProgress progress)
	{
		// A report can arrive after the work has finished, and must not overwrite the final status.
		if (!IsRunning)
		{
			return;
		}

		StatusText = progress.Label;
		StepText = progress.StepCount > 1 ? $"Step {progress.Step} of {progress.StepCount}" : string.Empty;
		IsIndeterminate = progress.Download is null;
		Fraction = progress.Download?.Fraction ?? 0;
	}

	private async Task HandleFailureAsync(Exception exception)
	{
		// Pressing Cancel, or answering No to a question, is the user's own choice and not an error.
		if (exception is OperationCanceledException or InstallCancelledException or UninstallCancelledException or SetupCancelledException)
		{
			StatusText = "Cancelled";

			return;
		}

		FailureInfo failure = FailureClassifier.Classify(exception);

		StatusText = "Failed";

		DialogRequest request = new()
		{
			Title = exception is GameRunningException ? "Close the game first" : "Something went wrong",
			Message = failure.Message,

			// Anything the client did not anticipate gets its full detail, because a bare message would make a bug impossible to report.
			Details = failure.IsExpected ? null : exception.ToString(),
			Buttons = [new DialogButtonSpec("Close", DialogButtonKind.Primary)],
			CancelIndex = 0,
		};

		await _dialogs.ShowAsync(request, CancellationToken.None);
	}
}
