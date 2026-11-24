namespace TLDWorkshop.Cli;

// What the user has already answered on the command line, so a question that would otherwise need a human does not stop a script.
internal sealed record PromptPolicy
{
	// Covers installing dependencies and editing the game's assembly.
	public bool AssumeYes { get; init; }

	// Covers replacing files that were not installed by this client, or that belong to another mod.
	public bool Overwrite { get; init; }

	// Covers removing a mod that other installed mods depend on.
	public bool Force { get; init; }
}
