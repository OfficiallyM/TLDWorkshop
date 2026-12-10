using System.CommandLine;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core.Updates;

namespace TLDWorkshop.Cli;

internal static class UpdateCommand
{
	// The process name of the app, which shares the install folder with this command.
	private const string AppProcessName = "TLDWorkshop";

	public static Command Create()
	{
		Option<bool> check = new("--check") { Description = "Only say whether a newer release is available." };

		Command command = new("self-update", "Updates TLDWorkshop itself to the newest release.");
		command.Options.Add(check);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			async services =>
			{
				IUpdateService updates = services.GetRequiredService<IUpdateService>();

				if (!updates.IsSupported)
				{
					Console.Error.WriteLine("This copy was not set up by the installer, so it cannot update itself.");
					return 1;
				}

				ClientUpdate? update = await updates.CheckAsync(cancellationToken);

				if (update is null)
				{
					Console.WriteLine("TLDWorkshop is up to date.");
					return 0;
				}

				Console.WriteLine($"Version {update.Version} is available.");

				if (parseResult.GetValue(check))
				{
					return 0;
				}

				// The update would close the app without warning, perhaps in the middle of installing a mod.
				if (IsAppRunning())
				{
					Console.Error.WriteLine("Close TLDWorkshop first, or update from inside it.");
					return 1;
				}

				Console.Error.WriteLine("Downloading...");
				await updates.DownloadAsync(update, cancellationToken: cancellationToken);

				updates.ApplyOnExit(update, restart: false);
				Console.WriteLine("The update will be installed now that this command has finished.");

				return 0;
			}));

		return command;
	}

	private static bool IsAppRunning()
	{
		Process[] processes = Process.GetProcessesByName(AppProcessName);

		foreach (Process process in processes)
		{
			process.Dispose();
		}

		return processes.Length > 0;
	}
}
