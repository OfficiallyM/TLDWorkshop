using CommunityToolkit.Mvvm.ComponentModel;

namespace TLDWorkshop.Ui.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
	// Called each time the screen is navigated to, so a screen can refresh anything another screen may have changed.
	public virtual void OnShown()
	{
	}
}
