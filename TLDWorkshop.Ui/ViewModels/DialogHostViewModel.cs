using CommunityToolkit.Mvvm.ComponentModel;
using TLDWorkshop.Ui.Dialogs;

namespace TLDWorkshop.Ui.ViewModels;

public sealed partial class DialogHostViewModel : ViewModelBase
{
	private readonly SemaphoreSlim _queue = new(1, 1);

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsOpen))]
	public partial DialogViewModel? Current { get; set; }

	public bool IsOpen => Current is not null;

	// Has to be called on the UI thread. Dialogs wait their turn, so two questions asked together are shown one after the other.
	public async Task<DialogOutcome> ShowAsync(DialogRequest request, CancellationToken cancellationToken)
	{
		await _queue.WaitAsync(cancellationToken);

		try
		{
			DialogViewModel dialog = new(request);
			Current = dialog;

			// If the operation is cancelled while the question is open, it is answered as if the safe button had been pressed.
			using CancellationTokenRegistration registration = cancellationToken.Register(dialog.Cancel);

			return await dialog.Completion;
		}
		finally
		{
			Current = null;
			_queue.Release();
		}
	}
}
