using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Discovery;

public interface IModsFolderScanner
{
	// Finds the mods in the Mods folder that this client did not install, such as the ones from the old workshop or copied in by hand.
	// The workshop's listing is only used to recognise them, so pass null when it could not be fetched and they are listed without a match.
	// Throws IOException or UnauthorizedAccessException if the folder cannot be read. A missing folder is not an error, and finds nothing.
	Task<IReadOnlyList<DetectedMod>> ScanAsync(
		string modsFolder,
		IReadOnlyList<ManifestModDto>? workshop,
		CancellationToken cancellationToken = default);
}
