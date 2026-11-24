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

			services.AddSingleton<IConflictResolver>(new ConsoleConflictResolver(policy));
			services.AddWorkshopCore(ClientPaths.ForCurrentUser(), BackendDefaults.Resolve());

			await using ServiceProvider provider = services.BuildServiceProvider();

			return await command(provider);
		}
		catch (Exception ex)
		{
			FailureInfo failure = FailureClassifier.Classify(ex);

			// Anything unexpected gets its full detail, because a bare message would make a bug in the client impossible to report.
			Console.Error.WriteLine(failure.IsExpected ? failure.Message : ex.ToString());

			return failure.ExitCode;
		}
	}
}
