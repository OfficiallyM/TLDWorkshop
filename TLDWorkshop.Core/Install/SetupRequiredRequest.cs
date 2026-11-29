using TLDWorkshop.Core.Setup;

namespace TLDWorkshop.Core.Install;

// Asks the user whether to get the game ready for mods before the mod they asked for is installed.
public sealed record SetupRequiredRequest
{
	public required string ModSlug { get; init; }

	public required string ModName { get; init; }

	// Why the game is not ready. It is never Ready, and never one of the states that setup cannot fix.
	public required SetupState State { get; init; }
}
