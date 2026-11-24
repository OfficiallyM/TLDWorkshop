using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Cli;

internal static class ConfigCommands
{
	public static Command Create()
	{
		Command config = new("config", "Shows and changes the client's settings.");

		config.Subcommands.Add(List());
		config.Subcommands.Add(Get());
		config.Subcommands.Add(Set());
		config.Subcommands.Add(Reset());

		return config;
	}

	private static Command List()
	{
		Command command = new("list", "Lists every setting with its current value.");

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			services =>
			{
				ISettingsService settings = services.GetRequiredService<ISettingsService>();

				foreach (ISettingDefinition definition in settings.Definitions)
				{
					Console.WriteLine($"{definition.Key,-20} {settings.GetText(definition),-8} {definition.Description}");
				}

				return Task.FromResult(0);
			}));

		return command;
	}

	private static Command Get()
	{
		Argument<string> key = new("key") { Description = "The setting's name." };

		Command command = new("get", "Shows the value of one setting.");
		command.Arguments.Add(key);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			services =>
			{
				ISettingsService settings = services.GetRequiredService<ISettingsService>();
				string name = parseResult.GetValue(key)!;
				ISettingDefinition? definition = settings.Find(name);

				if (definition is null)
				{
					Console.Error.WriteLine($"There is no setting called '{name}'.");
					return Task.FromResult(1);
				}

				Console.WriteLine(settings.GetText(definition));
				return Task.FromResult(0);
			}));

		return command;
	}

	private static Command Set()
	{
		Argument<string> key = new("key") { Description = "The setting's name." };
		Argument<string> value = new("value") { Description = "The new value." };

		Command command = new("set", "Changes a setting.");
		command.Arguments.Add(key);
		command.Arguments.Add(value);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			services => Task.FromResult(Report(services.GetRequiredService<ISettingsService>().SetText(parseResult.GetValue(key)!, parseResult.GetValue(value)!)))));

		return command;
	}

	private static Command Reset()
	{
		Argument<string> key = new("key") { Description = "The setting's name." };

		Command command = new("reset", "Puts a setting back to its default.");
		command.Arguments.Add(key);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			services => Task.FromResult(Report(services.GetRequiredService<ISettingsService>().Reset(parseResult.GetValue(key)!)))));

		return command;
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
