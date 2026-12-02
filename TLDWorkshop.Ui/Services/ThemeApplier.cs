using Avalonia;
using Avalonia.Styling;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Ui.Services;

public static class ThemeApplier
{
	public static void Apply(ThemeMode mode)
	{
		if (Application.Current is null)
		{
			return;
		}

		Application.Current.RequestedThemeVariant = mode switch
		{
			ThemeMode.Light => ThemeVariant.Light,
			ThemeMode.Dark => ThemeVariant.Dark,
			_ => ThemeVariant.Default,
		};
	}
}
