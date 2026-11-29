namespace TLDWorkshop.Core.Install;

// Asks the user to approve an install that a web page requested, so a page cannot change the game's mods without them seeing it.
public sealed record WebInstallRequest
{
	public required string ModSlug { get; init; }

	public required string ModName { get; init; }

	public required IReadOnlyList<string> Authors { get; init; }

	// The version that will be installed, which is the current one when the link did not ask for a specific version.
	public required string Version { get; init; }

	// Null when the mod is not installed yet.
	public string? InstalledVersion { get; init; }
}
