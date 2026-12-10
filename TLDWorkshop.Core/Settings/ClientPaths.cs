namespace TLDWorkshop.Core.Settings;

// Where the client keeps its own files. None of these are settings, because users are not expected to move them.
public sealed class ClientPaths
{
	private const string GameAppId = "1017180";

	public ClientPaths(string dataFolder)
	{
		DataFolder = Path.GetFullPath(dataFolder);
	}

	public string DataFolder { get; }

	public string StateDatabase => Path.Combine(DataFolder, "state.db");

	public string BackupFolder => Path.Combine(DataFolder, "backups");

	public string SettingsFile => Path.Combine(DataFolder, "settings.json");

	public string ThumbnailFolder => Path.Combine(DataFolder, "thumbnails");

	// Held by the process that is handling install links, so a second launch hands its link over instead of running beside it.
	public string LinkHandlerLock => Path.Combine(DataFolder, "linkhandler.lock");

	public static ClientPaths ForCurrentUser()
	{
		// The data lives outside the install folder because an update replaces that folder, and the state database must outlive it.
		// On Linux this resolves to XDG_DATA_HOME when it is set, otherwise ~/.local/share.
		string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

		return new ClientPaths(Path.Combine(root, OperatingSystem.IsWindows() ? "TLDWorkshopData" : "tldworkshop"));
	}

	// The mod loader writes this and lists every mod it has seen, whoever installed it.
	public static string LoaderManifestFile(string modsFolder)
	{
		return Path.Combine(modsFolder, "Loader", "Manifest.json");
	}

	public void EnsureDataFolder()
	{
		Directory.CreateDirectory(DataFolder);
	}

	// Returns null on Linux when no game folder is given, because the folder is inside the game's Proton prefix and that is found from the game.
	public string? ModsFolder(string? gameInstallDirectory)
	{
		if (OperatingSystem.IsWindows())
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TheLongDrive", "Mods");
		}

		if (gameInstallDirectory is null)
		{
			return null;
		}

		// The game folder is <library>/steamapps/common/<game>, and its Proton prefix is in compatdata beside common.
		string? commonDirectory = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameInstallDirectory)));
		string? steamApps = commonDirectory is null ? null : Path.GetDirectoryName(commonDirectory);

		if (steamApps is null)
		{
			return null;
		}

		return Path.Combine(steamApps, "compatdata", GameAppId, "pfx", "drive_c", "users", "steamuser", "Documents", "TheLongDrive", "Mods");
	}
}
