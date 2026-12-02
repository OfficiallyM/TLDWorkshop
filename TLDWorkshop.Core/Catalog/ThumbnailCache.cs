using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Core.Catalog;

// Files are named by their SHA-256, so a mod that changes its thumbnail gets a new file and the old one is simply never asked for again.
public sealed class ThumbnailCache : IThumbnailCache
{
	private const int MaxConcurrentDownloads = 4;

	private static readonly Regex HashPattern = new("^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant);

	private readonly IWorkshopApiClient _api;
	private readonly ClientPaths _paths;
	private readonly SemaphoreSlim _slots = new(MaxConcurrentDownloads);
	private readonly ConcurrentDictionary<string, Task<string?>> _inFlight = new(StringComparer.OrdinalIgnoreCase);

	public ThumbnailCache(IWorkshopApiClient api, ClientPaths paths)
	{
		_api = api;
		_paths = paths;
	}

	public Task<string?> GetAsync(ThumbnailDto thumbnail, CancellationToken cancellationToken = default)
	{
		// The hash becomes a file name, so anything that is not a plain SHA-256 is refused rather than trusted.
		if (!HashPattern.IsMatch(thumbnail.Sha256))
		{
			return Task.FromResult<string?>(null);
		}

		string path = Path.Combine(_paths.ThumbnailFolder, thumbnail.Sha256.ToLowerInvariant());

		if (File.Exists(path))
		{
			return Task.FromResult<string?>(path);
		}

		// The download is not tied to this caller's token, because a card scrolled out of view must not cancel a download another card is waiting on.
		Task<string?> download = _inFlight.GetOrAdd(thumbnail.Sha256, _ => DownloadAsync(thumbnail, path));

		return download.WaitAsync(cancellationToken);
	}

	private async Task<string?> DownloadAsync(ThumbnailDto thumbnail, string path)
	{
		// Without this a download that finishes straight away would remove its entry before GetOrAdd has stored it, and leave a stale one behind.
		await Task.Yield();

		try
		{
			await _slots.WaitAsync();

			try
			{
				await _api.DownloadThumbnailAsync(thumbnail, path);

				return path;
			}
			finally
			{
				_slots.Release();
			}
		}
		catch (Exception ex) when (ex is HttpRequestException or WorkshopApiException or DownloadVerificationException or IOException or OperationCanceledException)
		{
			// A missing picture is cosmetic, and nothing is remembered about the failure, so the next request tries again.
			// A cancellation here can only be the HttpClient timing out, because no token is passed.
			return null;
		}
		finally
		{
			_inFlight.TryRemove(thumbnail.Sha256, out _);
		}
	}
}
