using Avalonia;
using TLDWorkshop.Core.Links;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Ui;

internal sealed class Program
{
	// Nothing that needs Avalonia or a synchronisation context may run before the app is built, because neither exists yet.
	[STAThread]
	public static void Main(string[] args)
	{
		string? link = args.Length > 0 ? args[0] : null;

		// The relay cannot carry these, so a stand-in that is also invalid takes their place and the user still gets told.
		if (link is not null && (link.Length > InstallLinkParser.MaxLinkLength || link.Contains('\n')))
		{
			link = $"{SchemeRegistration.Scheme}://invalid";
		}

		LinkRelay relay = new(ClientPaths.ForCurrentUser());

		try
		{
			// Blocking is safe here, and keeps the window on the thread marked above.
			if (relay.ClaimOrForwardAsync(link).GetAwaiter().GetResult() == LinkRelayRole.Forwarded)
			{
				return;
			}

			Relay = relay;
			StartupLink = link;
		}
		catch (LinkRelayException ex)
		{
			StartupError = ex.Message;
		}

		try
		{
			BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
		}
		finally
		{
			// Run on the thread pool, because Avalonia leaves this thread expecting a message loop that has stopped, and waiting here directly never returns.
			Task.Run(() => relay.DisposeAsync().AsTask()).GetAwaiter().GetResult();
		}
	}

	// Null when another process holds the relay and did not answer, and in the visual designer.
	public static ILinkRelay? Relay { get; private set; }

	public static string? StartupLink { get; private set; }

	public static string? StartupError { get; private set; }

	// The visual designer calls this too, so it has to stay.
	public static AppBuilder BuildAvaloniaApp()
	{
		return AppBuilder.Configure<App>()
			.UsePlatformDetect()
#if DEBUG
			.WithDeveloperTools()
#endif
			.WithInterFont()
			.LogToTrace();
	}
}
