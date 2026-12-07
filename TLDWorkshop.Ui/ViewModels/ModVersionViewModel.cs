using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Ui.ViewModels;

// One version in the mod details list.
public sealed partial class ModVersionViewModel : ObservableObject
{
	public ModVersionViewModel(VersionDto version, bool isRecommended, Func<ModVersionViewModel, Task> install, Func<bool> canStart)
	{
		Version = version.Version;
		IsRecommended = isRecommended;
		IsBeta = version.Type == VersionType.Beta;
		Details = $"{version.Date:d} · {ModDetailsViewModel.FormatSize(version.File.Size)}";
		Changelog = version.Changelog?.Trim() ?? string.Empty;
		InstallCommand = new AsyncRelayCommand(() => install(this), canStart);
	}

	public string Version { get; }

	public string Title => $"Version {Version}";

	public string Details { get; }

	public string Changelog { get; }

	public bool HasChangelog => Changelog.Length > 0;

	public bool IsRecommended { get; }

	public bool IsBeta { get; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanInstall))]
	public partial bool IsInstalled { get; set; }

	public bool CanInstall => !IsInstalled;

	public IAsyncRelayCommand InstallCommand { get; }
}
