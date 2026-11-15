namespace TLDWorkshop.Core.Models;

public sealed record ManifestDto
{
	public required IReadOnlyList<ManifestModDto> Mods { get; init; }
}
