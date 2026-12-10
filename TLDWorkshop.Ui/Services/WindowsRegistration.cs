using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using TLDWorkshop.Core.Links;

namespace TLDWorkshop.Ui.Services;

// What installing adds to Windows outside the install folder: the link scheme, and the command line on the user's PATH.
// Everything is per user, so no administrator rights are needed.
[SupportedOSPlatform("windows")]
internal static class WindowsRegistration
{
	private const string SchemeKey = @"Software\Classes\" + SchemeRegistration.Scheme;

	// Safe to run again, so an update can use it to repair or change what an older version registered.
	public static void Register()
	{
		string appFolder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

		RegisterScheme(Environment.ProcessPath!);
		WriteCommandShim(CommandFolder(appFolder));
		EditUserPath(path => AddToPath(path, CommandFolder(appFolder)));
	}

	public static void Unregister()
	{
		string appFolder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

		Registry.CurrentUser.DeleteSubKeyTree(SchemeKey, throwOnMissingSubKey: false);
		EditUserPath(path => RemoveFromPath(path, CommandFolder(appFolder)));
	}

	internal static string AddToPath(string path, string folder)
	{
		string others = RemoveFromPath(path, folder);

		return others.Length == 0 ? folder : $"{others.TrimEnd(';')};{folder}";
	}

	internal static string RemoveFromPath(string path, string folder)
	{
		return string.Join(';', path.Split(';').Where(entry => !string.Equals(entry.TrimEnd('\\'), folder, StringComparison.OrdinalIgnoreCase)));
	}

	// Beside the app folder rather than inside it, because an update replaces that folder.
	private static string CommandFolder(string appFolder)
	{
		return Path.Combine(Path.GetDirectoryName(appFolder)!, "bin");
	}

	private static void RegisterScheme(string executable)
	{
		using RegistryKey scheme = Registry.CurrentUser.CreateSubKey(SchemeKey);
		scheme.SetValue(null, "URL:TLDWorkshop");
		scheme.SetValue("URL Protocol", "");

		using RegistryKey command = scheme.CreateSubKey(@"shell\open\command");
		command.SetValue(null, $"\"{executable}\" {string.Join(' ', SchemeRegistration.Arguments("\"%1\""))}");
	}

	// Only this file goes on the PATH, so the app's own libraries are not exposed to every other program.
	private static void WriteCommandShim(string commandFolder)
	{
		Directory.CreateDirectory(commandFolder);
		File.WriteAllText(Path.Combine(commandFolder, "tldw.cmd"), "@\"%~dp0..\\current\\tldw.exe\" %*\r\n");
	}

	// Reads and writes the registry directly, because the Environment class would expand every %VARIABLE% in the user's PATH and save the result.
	private static void EditUserPath(Func<string, string> edit)
	{
		using RegistryKey environment = Registry.CurrentUser.CreateSubKey("Environment");
		string path = (string)environment.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames);
		string edited = edit(path);

		if (edited == path)
		{
			return;
		}

		RegistryValueKind kind = path.Length == 0 ? RegistryValueKind.ExpandString : environment.GetValueKind("Path");
		environment.SetValue("Path", edited, kind);

		// Tells Explorer to reload, so terminals opened from now on see the change.
		SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "Environment", 0x0002, 1000, out _);
	}

	[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);
}
