using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Catalog;

public sealed class ModCatalog : IModCatalog
{
	private readonly IWorkshopApiClient _api;
	private readonly SemaphoreSlim _gate = new(1, 1);

	private volatile IReadOnlyList<ManifestModDto>? _mods;

	public ModCatalog(IWorkshopApiClient api)
	{
		_api = api;
	}

	public async Task<IReadOnlyList<ManifestModDto>> GetModsAsync(bool refresh = false, CancellationToken cancellationToken = default)
	{
		IReadOnlyList<ManifestModDto>? cached = _mods;

		if (cached is not null && !refresh)
		{
			return cached;
		}

		// One fetch at a time, so a screen and a link handler asking together do not download the manifest twice.
		await _gate.WaitAsync(cancellationToken);

		try
		{
			// Another caller may have loaded it while this one waited, but a refresh that was asked for still goes ahead.
			if (_mods is not null && !refresh)
			{
				return _mods;
			}

			ManifestDto manifest = await _api.GetManifestAsync(cancellationToken);
			_mods = manifest.Mods;

			return manifest.Mods;
		}
		finally
		{
			_gate.Release();
		}
	}
}
