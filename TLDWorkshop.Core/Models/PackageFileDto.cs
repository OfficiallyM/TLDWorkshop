namespace TLDWorkshop.Core.Models;

// One file inside a zip package.
public sealed record PackageFileDto
{
	// Relative to the Mods folder, with forward slashes.
	public required string Path { get; init; }

	public required string Sha256 { get; init; }
}
