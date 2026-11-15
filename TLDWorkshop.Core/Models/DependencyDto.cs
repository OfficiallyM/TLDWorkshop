namespace TLDWorkshop.Core.Models;

public sealed record DependencyDto
{
	public required string Slug { get; init; }

	public required string Name { get; init; }
}
