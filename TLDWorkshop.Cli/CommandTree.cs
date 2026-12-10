using System.CommandLine;

namespace TLDWorkshop.Cli;

internal static class CommandTree
{
	public static RootCommand Create()
	{
		RootCommand root = new("Installs and manages mods and the mod loader for The Long Drive.");

		foreach (Command command in ModCommands.Create())
		{
			root.Subcommands.Add(command);
		}

		root.Subcommands.Add(HandleCommand.Create());
		root.Subcommands.Add(GameCommands.Create());
		root.Subcommands.Add(ConfigCommands.Create());
		root.Subcommands.Add(UpdateCommand.Create());

		return root;
	}
}
