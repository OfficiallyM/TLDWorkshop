using System.Windows.Input;

namespace TLDWorkshop.Ui.ViewModels;

public sealed class DialogButtonViewModel
{
	public DialogButtonViewModel(string text, bool isPrimary, bool isDanger, ICommand command)
	{
		Text = text;
		IsPrimary = isPrimary;
		IsDanger = isDanger;
		Command = command;
	}

	public string Text { get; }

	public bool IsPrimary { get; }

	public bool IsDanger { get; }

	public ICommand Command { get; }
}
