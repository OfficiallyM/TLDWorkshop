using System.Diagnostics;

namespace TLDWorkshop.Core.Game;

public sealed class GameProcess : IGameProcess
{
	private const string ProcessName = "TheLongDrive";
	private const string ExecutableFileName = ProcessName + ".exe";

	public bool IsRunning()
	{
		if (OperatingSystem.IsWindows())
		{
			Process[] processes = Process.GetProcessesByName(ProcessName);

			foreach (Process process in processes)
			{
				process.Dispose();
			}

			return processes.Length > 0;
		}

		return Directory.Exists("/proc") && Directory.EnumerateDirectories("/proc").Any(IsGameUnderProton);
	}

	// Linux cuts process names short and the game runs through Proton, so the command it was started with is read instead.
	private static bool IsGameUnderProton(string processFolder)
	{
		try
		{
			string command = File.ReadAllText(Path.Combine(processFolder, "cmdline")).Split('\0')[0];

			// Proton may give either kind of path, so both separators are looked for.
			string fileName = command[(command.LastIndexOfAny(['/', '\\']) + 1)..];

			return string.Equals(fileName, ExecutableFileName, StringComparison.OrdinalIgnoreCase);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// Processes end while being looked at, and some belong to other users.
			return false;
		}
	}
}
