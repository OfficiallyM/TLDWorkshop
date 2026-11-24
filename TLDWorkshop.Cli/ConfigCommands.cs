using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Cli;

internal static class ConfigCommands
{
	public static int Run(ISettingsService settings, string[] args)
	{
		string action = args.Length >= 1 ? args[0].ToLowerInvariant() : "list";

		switch (action)
		{
			case "list":
				foreach (ISettingDefinition definition in settings.Definitions)
				{
					Console.WriteLine($"{definition.Key,-20} {settings.GetText(definition),-8} {definition.Description}");
				}

				return 0;

			case "get" when args.Length >= 2:
				ISettingDefinition? found = settings.Find(args[1]);

				if (found is null)
				{
					Console.Error.WriteLine($"There is no setting called '{args[1]}'.");
					return 1;
				}

				Console.WriteLine(settings.GetText(found));
				return 0;

			case "set" when args.Length >= 3:
				return Report(settings.SetText(args[1], string.Join(' ', args.Skip(2))));

			case "reset" when args.Length >= 2:
				return Report(settings.Reset(args[1]));

			default:
				Console.WriteLine("Usage: tldw config [list|get <key>|set <key> <value>|reset <key>]");
				return 1;
		}
	}

	private static int Report(SettingResult result)
	{
		if (result.Succeeded)
		{
			return 0;
		}

		Console.Error.WriteLine(result.Error);
		return 1;
	}
}
