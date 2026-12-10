using CommunityToolkit.Mvvm.ComponentModel;
using TLDWorkshop.Core.Settings;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

// Every change is saved as soon as it is made, so there is no Save button.
public sealed partial class SettingsViewModel : ViewModelBase
{
	private readonly ISettingsService _settings;

	public SettingsViewModel(ISettingsService settings, ClientPaths paths, UpdateViewModel updates)
	{
		_settings = settings;
		Updates = updates;
		DataFolder = paths.DataFolder;

		Load();
	}

	public static IReadOnlyList<ThemeMode> ThemeModes { get; } = Enum.GetValues<ThemeMode>();

	public string DataFolder { get; }

	public UpdateViewModel Updates { get; }

	[ObservableProperty]
	public partial ThemeMode Theme { get; set; }

	[ObservableProperty]
	public partial bool ConfirmWebInstalls { get; set; }

	[ObservableProperty]
	public partial bool AutoRepatch { get; set; }

	public override void OnShown()
	{
		// The command line may have changed a setting since it was last read.
		_settings.Reload();
		Load();
	}

	partial void OnThemeChanged(ThemeMode value)
	{
		ThemeApplier.Apply(value);
		Save(SettingDefinitions.PreferredTheme, value);
	}

	partial void OnConfirmWebInstallsChanged(bool value) => Save(SettingDefinitions.ConfirmWebInstalls, value);

	partial void OnAutoRepatchChanged(bool value) => Save(SettingDefinitions.AutoRepatch, value);

	private void Load()
	{
		Theme = _settings.Get(SettingDefinitions.PreferredTheme);
		ConfirmWebInstalls = _settings.Get(SettingDefinitions.ConfirmWebInstalls);
		AutoRepatch = _settings.Get(SettingDefinitions.AutoRepatch);
	}

	private void Save<T>(SettingDefinition<T> definition, T value) where T : notnull
	{
		// Loading a value also lands here, and that must not write the file.
		if (!EqualityComparer<T>.Default.Equals(_settings.Get(definition), value))
		{
			_settings.Set(definition, value);
		}
	}
}
