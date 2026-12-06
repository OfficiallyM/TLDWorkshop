using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Discovery;

// Everything there is on this machine, whoever installed it. Every front end asks here, so they all agree.
public interface IModInventory
{
	// Given the workshop's listing, this first brings the records up to date: saved names and pictures are refreshed, and with adopt true, mods that are exactly a workshop file start being tracked.
	// Pass a null listing when the workshop cannot be reached, and nothing is matched or changed.
	// Pass adopt false while something else is writing to the Mods folder.
	Task<ModInventoryResult> LoadAsync(
		IReadOnlyList<ManifestModDto>? workshop,
		bool adopt = true,
		CancellationToken cancellationToken = default);
}
