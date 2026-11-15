namespace TLDWorkshop.Core.Models;

public sealed record VersionDto
{
	public required string Version { get; init; }

	public required VersionType Type { get; init; }

	public required DateOnly Date { get; init; }

	public string? Changelog { get; init; }

	public required FileDto File { get; init; }
}
