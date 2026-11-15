namespace TLDWorkshop.Core.Install;

// Thrown when an install fails after earlier mods in the same operation were already installed, so the caller knows what state things are in.
public sealed class PartialInstallException : Exception
{
	public PartialInstallException(string failedSlug, IReadOnlyList<string> installedSlugs, Exception inner)
		: base($"Installing '{failedSlug}' failed after installing {string.Join(", ", installedSlugs)}: {inner.Message}", inner)
	{
		FailedSlug = failedSlug;
		InstalledSlugs = installedSlugs;
	}

	public string FailedSlug { get; }

	// These stay installed because they are valid on their own.
	public IReadOnlyList<string> InstalledSlugs { get; }
}
