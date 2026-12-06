using System.CommandLine;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Links;

namespace TLDWorkshop.Cli;

// What the operating system runs when a tldw:// link is opened, but it can be run by hand with the same link.
internal static class HandleCommand
{
	// How long to wait for another link after the last one, so a few mods chosen in quick succession share one window.
	private static readonly TimeSpan IdleWindow = TimeSpan.FromSeconds(2);

	public static Command Create()
	{
		Argument<string> url = new("url") { Description = "The tldw:// link to handle." };
		Option<bool> yes = CliOptions.Yes();
		Option<bool> overwrite = CliOptions.Overwrite();
		Option<bool> pause = new("--pause") { Description = "Wait for Enter before exiting, for when the window would close before the result can be read." };

		Command command = new("handle", "Handles a tldw:// install link, which is what the website's Install button opens.");
		command.Arguments.Add(url);
		command.Options.Add(yes);
		command.Options.Add(overwrite);
		command.Options.Add(pause);

		command.SetAction(async (parseResult, cancellationToken) =>
		{
			int exitCode = await CliRunner.RunAsync(
				new PromptPolicy { AssumeYes = parseResult.GetValue(yes), Overwrite = parseResult.GetValue(overwrite) },
				cancellationToken,
				services => HandleAsync(services, parseResult.GetValue(url)!, cancellationToken));

			if (parseResult.GetValue(pause))
			{
				Pause();
			}

			return exitCode;
		});

		return command;
	}

	private static async Task<int> HandleAsync(IServiceProvider services, string url, CancellationToken cancellationToken)
	{
		// A link that cannot be parsed is refused here, so the caller is told straight away whichever instance would have handled it.
		if (!InstallLinkParser.TryParse(url, out _, out string? error))
		{
			throw new InvalidLinkException(error);
		}

		ILinkRelay relay = services.GetRequiredService<ILinkRelay>();

		if (await relay.ClaimOrForwardAsync(url, cancellationToken) == LinkRelayRole.Forwarded)
		{
			Console.Error.WriteLine("Another instance is already handling links, so this one was handed over to it.");
			return 0;
		}

		await Inventory.LoadAsync(services, cancellationToken);

		IInstallLinkHandler handler = services.GetRequiredService<IInstallLinkHandler>();
		int exitCode = await HandleOneAsync(handler, url, cancellationToken);

		// Links that arrive while this one is working are queued, and handled one after another.
		while (true)
		{
			if (relay.Incoming.TryRead(out string? next))
			{
				exitCode = FirstFailure(exitCode, await HandleOneAsync(handler, next, cancellationToken));
				continue;
			}

			if (!await WaitForLinkAsync(relay.Incoming, cancellationToken))
			{
				break;
			}
		}

		await relay.StopAcceptingAsync();

		// A link that was accepted just as the window closed is still handled, because the sender was already told it would be.
		await foreach (string late in relay.Incoming.ReadAllAsync(cancellationToken))
		{
			exitCode = FirstFailure(exitCode, await HandleOneAsync(handler, late, cancellationToken));
		}

		return exitCode;
	}

	// One link failing must not stop the ones queued behind it, so failures are reported here and not thrown.
	private static async Task<int> HandleOneAsync(IInstallLinkHandler handler, string url, CancellationToken cancellationToken)
	{
		try
		{
			InstallResult result = await handler.HandleAsync(url, new ConsoleProgress(), cancellationToken);

			foreach (InstalledMod dependency in result.Dependencies)
			{
				Console.WriteLine($"Installed dependency {dependency.Slug} {dependency.Version}.");
			}

			Console.WriteLine($"Installed {result.Mod.Slug} {result.Mod.Version}.");
			return 0;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return CliRunner.Report(ex);
		}
	}

	private static async Task<bool> WaitForLinkAsync(ChannelReader<string> incoming, CancellationToken cancellationToken)
	{
		using CancellationTokenSource idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		idle.CancelAfter(IdleWindow);

		try
		{
			return await incoming.WaitToReadAsync(idle.Token);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			// The window ran out with nothing arriving, which is the normal way for this to end.
			return false;
		}
	}

	private static int FirstFailure(int current, int next)
	{
		return current != 0 ? current : next;
	}

	private static void Pause()
	{
		// With input redirected nobody can press Enter, and waiting would hang a script.
		if (Console.IsInputRedirected)
		{
			return;
		}

		Console.Error.Write("Press Enter to close.");
		Console.ReadLine();
	}
}
