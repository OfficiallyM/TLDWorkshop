using Microsoft.Data.Sqlite;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Discovery;

public sealed class ModInventory : IModInventory
{
	private readonly IInstallStore _store;
	private readonly IModsFolderScanner _scanner;
	private readonly ModsFolderLocator _modsFolder;
	private readonly Func<IModInstaller> _installer;

	// The installer needs the game to be found, so it is only asked for once there is something to adopt.
	public ModInventory(IInstallStore store, IModsFolderScanner scanner, ModsFolderLocator modsFolder, Func<IModInstaller> installer)
	{
		_store = store;
		_scanner = scanner;
		_modsFolder = modsFolder;
		_installer = installer;
	}

	public async Task<ModInventoryResult> LoadAsync(
		IReadOnlyList<ManifestModDto>? workshop,
		bool adopt = true,
		CancellationToken cancellationToken = default)
	{
		if (workshop is not null)
		{
			SaveListings(workshop);
		}

		IReadOnlyList<DetectedMod> found = Array.Empty<DetectedMod>();
		bool unreadable = false;

		try
		{
			string? folder = _modsFolder.Locate();

			if (folder is not null)
			{
				found = await _scanner.ScanAsync(folder, workshop, cancellationToken);

				// Scanned again afterwards, because what was adopted is no longer merely found.
				if (adopt && await AdoptMatchesAsync(found, cancellationToken))
				{
					found = await _scanner.ScanAsync(folder, workshop, cancellationToken);
				}
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
		{
			unreadable = true;
		}

		return new ModInventoryResult { Installed = ReadInstalled(), Found = found, FolderUnreadable = unreadable };
	}

	private List<InstalledMod> ReadInstalled()
	{
		return _store.GetInstalledMods().Where(mod => !LoaderSlugs.IsLoader(mod.Slug)).ToList();
	}

	// Keeps the saved names and pictures current, and fills them in for mods installed before they were saved.
	private void SaveListings(IReadOnlyList<ManifestModDto> workshop)
	{
		Dictionary<string, ManifestModDto> bySlug = workshop.ToDictionary(listing => listing.Slug, StringComparer.OrdinalIgnoreCase);

		try
		{
			foreach (InstalledMod mod in ReadInstalled())
			{
				if (bySlug.TryGetValue(mod.Slug, out ManifestModDto? listing) && (listing.Name != mod.Name || listing.Thumbnail != mod.Thumbnail))
				{
					_store.SetListing(mod.Slug, listing.Name, listing.Thumbnail);
				}
			}
		}
		catch (SqliteException)
		{
			// Only the saved copy is out of date, and the next load tries again.
		}
	}

	// Starts tracking every mod that is exactly the workshop's file, because there is nothing to ask the user about one. Returns whether any were.
	private async Task<bool> AdoptMatchesAsync(IReadOnlyList<DetectedMod> found, CancellationToken cancellationToken)
	{
		List<DetectedMod> matches = found.Where(mod => mod.Match == DetectedModMatch.Identical).ToList();

		if (matches.Count == 0)
		{
			return false;
		}

		IModInstaller installer = _installer();
		bool any = false;

		foreach (DetectedMod mod in matches)
		{
			any |= await installer.AdoptAsync(mod.Listing!, mod.FileName, cancellationToken);
		}

		return any;
	}
}
