namespace TLDWorkshop.Core.Models;

public sealed record ThumbnailDto
{
	public required string Url { get; init; }

	public required string Sha256 { get; init; }
}
