using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Catalog;

public interface IThumbnailCache
{
	// Returns the path of the cached image, downloading it first if it is not there yet, or null if it could not be fetched.
	// Cancelling only stops this caller waiting, because the download may be shared with another caller.
	Task<string?> GetAsync(ThumbnailDto thumbnail, CancellationToken cancellationToken = default);
}
