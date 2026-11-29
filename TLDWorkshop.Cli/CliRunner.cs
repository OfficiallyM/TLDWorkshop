using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Diagnostics;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Cli;

internal static class CliRunner
{
	// Builds the services for one command, runs it, and turns any failure into a message and an exit code.
	public static async Task<int> RunAsync(PromptPolicy policy, CancellationToken cancellationToken, Func<IServiceProvider, Task<int>> command)
	{
		try
		{
			ServiceCollection services = new();

			services.AddSingleton<IUserPrompter>(new ConsolePrompter(policy));
			services.AddWorkshopCore(ClientPaths.ForCurrentUser(), BackendDefaults.Resolve());

			await using ServiceProvider provider = services.BuildServiceProvider();

			return await command(provider);
		}
		catch (Exception ex)
		{
			return Report(ex);
		}
	}

	// Prints a failure and returns its exit code, for commands that carry on to the next item instead of stopping at the first failure.
	public static int Report(Exception exception)
	{
		FailureInfo failure = FailureClassifier.Classify(exception);

		// Anything unexpected gets its full detail, because a bare message would make a bug in the client impossible to report.
		Console.Error.WriteLine(failure.IsExpected ? failure.Message : exception.ToString());

		return failure.ExitCode;
	}
}
