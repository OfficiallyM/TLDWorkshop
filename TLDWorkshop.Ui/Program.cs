using Avalonia;

namespace TLDWorkshop.Ui;

internal sealed class Program
{
	// Nothing that needs Avalonia or a synchronisation context may run before the app is built, because neither exists yet.
	[STAThread]
	public static void Main(string[] args)
	{
		BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
	}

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
