namespace TLDWorkshop.Ui.ViewModels;

// Stands in for a screen that a later stage builds, so the sidebar already has its final shape.
public sealed class PlaceholderViewModel : ViewModelBase
{
	public PlaceholderViewModel(string title, string message)
	{
		Title = title;
		Message = message;
	}

	public string Title { get; }

	public string Message { get; }
}
