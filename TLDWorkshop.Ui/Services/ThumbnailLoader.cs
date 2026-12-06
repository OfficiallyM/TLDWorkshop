using System.Collections.Concurrent;
using Avalonia.Media.Imaging;
using TLDWorkshop.Core.Catalog;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Ui.Services;

// Turns a mod's thumbnail into a bitmap. Decoded pictures are kept, so a list that is rebuilt shows them at once instead of flashing empty.
public sealed class ThumbnailLoader
{
	// Larger than it is shown, so it stays sharp on a scaled display without holding the full picture in memory.
	private const int DecodeWidth = 128;

	private readonly IThumbnailCache _cache;
	private readonly ConcurrentDictionary<string, Bitmap> _decoded = new(StringComparer.OrdinalIgnoreCase);

	public ThumbnailLoader(IThumbnailCache cache)
	{
		_cache = cache;
	}

	// Never throws, because a picture is cosmetic. Returns null if there is nothing to show.
	public Task<Bitmap?> LoadAsync(ThumbnailDto thumbnail)
	{
		return _decoded.TryGetValue(thumbnail.Sha256, out Bitmap? bitmap)
			? Task.FromResult<Bitmap?>(bitmap)
			: Task.Run(() => DecodeAsync(thumbnail));
	}

	private async Task<Bitmap?> DecodeAsync(ThumbnailDto thumbnail)
	{
		try
		{
			string? path = await _cache.GetAsync(thumbnail);

			if (path is null)
			{
				return null;
			}

			using FileStream file = File.OpenRead(path);

			return _decoded.GetOrAdd(thumbnail.Sha256, Bitmap.DecodeToWidth(file, DecodeWidth));
		}
		catch (Exception)
		{
			// A file that is not a readable image can fail in the decoder in more than one way.
			return null;
		}
	}
}
