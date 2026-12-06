using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TLDWorkshop.Core.Discovery;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Ui.Services;

namespace TLDWorkshop.Ui.ViewModels;

// One row of mods found in the Mods folder that this client did not install. They cannot be uninstalled, because their files are not known, but the workshop version can be installed over them.
public sealed partial class DetectedModViewModel : ObservableObject
{
	public DetectedModViewModel(DetectedMod mod, bool workshopKnown, bool alreadyManaged, ThumbnailLoader thumbnails, Func<DetectedModViewModel, Task> install, Func<bool> canStart)
	{
		ManifestModDto? listing = mod.Listing;

		Listing = listing;
		FileName = mod.FileName;

		// An identical file is taken over without being asked, so a button is only for one that differs.
		// A workshop mod that is installed already would have its record replaced, so a second copy under another file name is left alone.
		CanInstall = listing is not null && mod.Match != DetectedModMatch.Identical && !alreadyManaged;
		InstallCommand = new AsyncRelayCommand(() => install(this), canStart);

		Name = listing?.Name ?? mod.Name ?? Path.GetFileNameWithoutExtension(mod.FileName);

		(StatusText, IsGood, IsWarning) = mod.Match switch
		{
			DetectedModMatch.Identical => ("Matches the workshop", true, false),
			DetectedModMatch.Different => ($"Differs from workshop version {listing!.Version.Version}", false, true),
			_ => ("Not in the workshop", false, false),
		};

		// Without the workshop's list nothing was looked up, so saying a mod is not in it would be wrong.
		HasStatus = workshopKnown;

		// The loader's version is only a guide, so once the files are known to be the workshop's, the workshop's own version is the one to show.
		string? version = mod.Match == DetectedModMatch.Identical ? listing!.Version.Version : mod.Version;
		string? authors = listing is { Authors.Count: > 0 } ? string.Join(", ", listing.Authors) : mod.Author;

		List<string> parts = new();

		if (version is not null)
		{
			parts.Add($"Version {version}");
		}

		if (authors is not null)
		{
			parts.Add("by " + authors);
		}

		parts.Add(mod.FileName);

		Details = string.Join(" · ", parts);
		SearchableText = string.Join('\n', Name, authors, mod.FileName);
		NotInWorkshop = workshopKnown && mod.Match == DetectedModMatch.NotInWorkshop;

		if (listing?.Thumbnail is ThumbnailDto thumbnail)
		{
			_ = LoadThumbnailAsync(thumbnails, thumbnail);
		}
	}

	// Null until it has loaded, and for good if the mod has none or it could not be fetched.
	[ObservableProperty]
	public partial Bitmap? Thumbnail { get; set; }

	public string Name { get; }

	public string Details { get; }

	// What the search box looks through.
	public string SearchableText { get; }

	public bool NotInWorkshop { get; }

	public string StatusText { get; }

	public bool HasStatus { get; }

	public bool IsGood { get; }

	public bool IsWarning { get; }

	public bool IsNeutral => !IsGood && !IsWarning;

	// Null when nothing in the workshop was matched.
	public ManifestModDto? Listing { get; }

	public string FileName { get; }

	public bool CanInstall { get; }

	public IAsyncRelayCommand InstallCommand { get; }

	public void NotifyCanExecuteChanged()
	{
		InstallCommand.NotifyCanExecuteChanged();
	}

	private async Task LoadThumbnailAsync(ThumbnailLoader thumbnails, ThumbnailDto thumbnail)
	{
		Thumbnail = await thumbnails.LoadAsync(thumbnail);
	}
}
