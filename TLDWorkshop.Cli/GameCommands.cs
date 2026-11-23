using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Setup;

namespace TLDWorkshop.Cli;

internal static class GameCommands
{
	public static void Print(SetupStatus status, bool verbose)
	{
		if (status.Game is null)
		{
			Console.WriteLine($"State:   {status.State}");
			Console.Error.WriteLine("Could not find The Long Drive in any Steam library.");
			return;
		}

		string build = status.Game.BuildId is null ? string.Empty : $" (build {status.Game.BuildId})";

		Console.WriteLine($"Game:    {status.Game.InstallDirectory}");
		Console.WriteLine($"Branch:  {status.Game.Branch}{build}");
		Console.WriteLine($"Loader:  {(status.LoaderInstalled ? "Installed" : "Not installed")}, {(status.Patch?.LoaderPresent == true ? "TLDLoader.dll present" : "TLDLoader.dll missing")}");

		foreach (LoaderFileProblem problem in status.LoaderProblems)
		{
			Console.WriteLine($"  {problem.Kind}: {problem.Path} ({problem.Root})");
		}

		Console.WriteLine($"Patch:   {status.Patch?.State}");

		if (status.LastPatch is not null)
		{
			string patchedBuild = status.LastPatch.BuildId is null ? string.Empty : $" on build {status.LastPatch.BuildId}";

			Console.WriteLine($"Patched by this client: {status.LastPatch.PatchedAt.LocalDateTime}{patchedBuild}");
		}

		Console.WriteLine($"State:   {status.State}");

		if (verbose && status.Patch is not null)
		{
			PrintTargets(status.Patch);
		}
	}

	private static void PrintTargets(PatchReport report)
	{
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
