using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Ui.Dialogs;

namespace TLDWorkshop.Ui.ViewModels;

public sealed partial class DialogViewModel : ViewModelBase
{
	private readonly TaskCompletionSource<DialogOutcome> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly int _cancelIndex;

	public DialogViewModel(DialogRequest request)
	{
		Title = request.Title;
		Message = request.Message;
		Lines = request.Lines;
		Details = request.Details;
		CheckBoxText = request.CheckBoxText;
		_cancelIndex = request.CancelIndex;

		Buttons = request.Buttons
			.Select((spec, index) => new DialogButtonViewModel(
				spec.Text,
				spec.Kind == DialogButtonKind.Primary,
				spec.Kind == DialogButtonKind.Danger,
				new RelayCommand(() => Choose(index))))
			.ToList();
	}

	public string Title { get; }

	public string Message { get; }

	public IReadOnlyList<string> Lines { get; }

	public string? Details { get; }

	public string? CheckBoxText { get; }

	public IReadOnlyList<DialogButtonViewModel> Buttons { get; }

	public bool HasLines => Lines.Count > 0;

	public bool HasDetails => !string.IsNullOrEmpty(Details);

	public bool HasCheckBox => CheckBoxText is not null;

	public Task<DialogOutcome> Completion => _completion.Task;

	[ObservableProperty]
	public partial bool IsChecked { get; set; }

	public void Cancel()
	{
		Choose(_cancelIndex);
	}

	private void Choose(int index)
	{
		_completion.TrySetResult(new DialogOutcome(index, IsChecked));
	}
}
