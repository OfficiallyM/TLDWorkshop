using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Catalog;

// The workshop's mods as the manifest lists them. The backend has no search or paging, so everything is held here and filtered locally.
public interface IModCatalog
{
	// The first call fetches the manifest, and later calls reuse it unless refresh is true.
	// A failed fetch throws and leaves whatever was loaded before in place, so a UI can keep showing the old list.
	Task<IReadOnlyList<ManifestModDto>> GetModsAsync(bool refresh = false, CancellationToken cancellationToken = default);
}
