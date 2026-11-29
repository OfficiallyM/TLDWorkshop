using System.CommandLine;

namespace TLDWorkshop.Cli;

// A new option is made each time because every command reads its own copy from its parse result.
internal static class CliOptions
{
	public static Option<bool> Yes()
	{
		return new Option<bool>("--yes", "-y") { Description = "Answer yes to confirmations, such as installing dependencies, editing the game's assembly or installing from a link." };
	}

	public static Option<bool> Overwrite()
	{
		return new Option<bool>("--overwrite") { Description = "Replace files that were not installed by this client or that belong to another mod." };
	}

	public static Option<bool> Force()
	{
		return new Option<bool>("--force") { Description = "Remove a mod even if other installed mods depend on it." };
	}

	public static Option<bool> Json()
	{
		return new Option<bool>("--json") { Description = "Write the result as JSON." };
	}
}
