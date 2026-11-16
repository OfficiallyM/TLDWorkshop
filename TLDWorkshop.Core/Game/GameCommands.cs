using TLDWorkshop.Core.Game;

public static class GameCommands
{
	public static int Status(bool verbose)
	{
		GameInstall? install = Locate();

		if (install is null)
		{
			return 1;
		}

		PrintHeader(install);

		PatchReport report;

		try
		{
			report = new GamePatchInspector().Inspect(install);
		}
		catch (Exception ex) when (ex is IOException or BadImageFormatException)
		{
			Console.Error.WriteLine($"Could not read the game assembly: {ex.Message}");
			return 1;
		}

		PrintReport(report, verbose);
		return 0;
	}

	public static int Change(string backupFolder, bool confirmed, bool patching)
	{
		GameInstall? install = Locate();

		if (install is null)
		{
			return 1;
		}

		PrintHeader(install);

		// The game assembly is not a file this client owns, so it is never edited without the user saying so.
		if (!confirmed)
		{
			Console.WriteLine();
			Console.WriteLine($"This will {(patching ? "patch" : "unpatch")} '{install.GameAssemblyPath}'.");
			Console.Write("  Continue? [y/N] ");

			// Anything unrecognised, or no input at all, cancels because that is the safe answer.
			if (Console.ReadLine()?.Trim().ToLowerInvariant() != "y")
			{
				Console.Error.WriteLine("Cancelled.");
				return 1;
			}
		}

		IGamePatcher patcher = new GamePatcher(new GamePatchInspector(), backupFolder);

		try
		{
			PatchReport report = patching ? patcher.Patch(install) : patcher.Unpatch(install);

			PrintReport(report, verbose: false);
			return 0;
		}
		catch (GameBranchNotSupportedException ex)
		{
			Console.Error.WriteLine(ex.Message);
			return 8;
		}
		catch (GamePatchException ex)
		{
			Console.Error.WriteLine(ex.Message);

			if (ex.InnerException is not null)
			{
				Console.Error.WriteLine($"  {ex.InnerException.Message}");
			}

			return 7;
		}
		catch (Exception ex) when (ex is IOException or BadImageFormatException)
		{
			Console.Error.WriteLine($"Could not read the game assembly: {ex.Message}");
			return 1;
		}
	}

	public static GameInstall? Locate()
	{
		IGameLocator locator = new SteamGameLocator();
		GameInstall? install = locator.Locate();

		if (install is null)
			Console.Error.WriteLine("Could not find The Long Drive in any Steam library.");

		return install;
	}

	private static void PrintHeader(GameInstall install)
	{
		string build = install.BuildId is null ? string.Empty : $" (build {install.BuildId})";

		Console.WriteLine($"Game:    {install.InstallDirectory}");
		Console.WriteLine($"Branch:  {install.Branch}{build}");
	}

	private static void PrintReport(PatchReport report, bool verbose)
	{
		Console.WriteLine($"Loader:  {(report.LoaderPresent ? "Present" : "Missing")}");
		Console.WriteLine($"State:   {report.State}");

		if (!verbose) return;

		foreach (PatchTargetReport target in report.Targets)
		{
			string outcome = !target.MethodFound ? "method not found" : target.IsPatched ? "patched" : "not patched";

			Console.WriteLine($"  {target.Target.TypeName}.{target.Target.MethodName} -> {target.Target.LoaderMethodName} ({target.Target.Position}): {outcome}");

			if (!target.MethodFound)
			{
				continue;
			}

			Console.WriteLine($"    {target.InstructionCount} instructions, {target.ReturnCount} return(s), {target.BranchesToFinalInstruction} branch(es) to the final instruction");


			foreach (string line in target.Preview)
			{
				Console.WriteLine($"      {line}");
			}
		}
	}
}
