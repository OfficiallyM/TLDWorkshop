using TLDWorkshop.Core.Game;

namespace TLDWorkshop.Core.Install;

// Remembers that this client patched a game folder, which is what separates a game update that undid the patch from a game that was never patched.
public sealed record PatchRecord
{
	public required string GameDirectory { get; init; }

	public required GameBranch Branch { get; init; }

	public string? BuildId { get; init; }

	public required DateTimeOffset PatchedAt { get; init; }
}
