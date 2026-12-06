using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Core.Install;

// Finds the Mods folder for a screen that only needs to look in it, so it can ask without building an installer.
public sealed class ModsFolderLocator
{
	private readonly ClientPaths _paths;
	private readonly IGameLocator _locator;

	public ModsFolderLocator(ClientPaths paths, IGameLocator locator)
	{
		_paths = paths;
		_locator = locator;
	}

	// Returns null on Linux when the game cannot be found, because the folder is inside the game's Proton prefix.
	public string? Locate()
	{
		// Windows keeps the folder in Documents, so the game only has to be found where the folder depends on it.
		return _paths.ModsFolder(null) ?? _paths.ModsFolder(_locator.Locate()?.InstallDirectory);
	}
}
