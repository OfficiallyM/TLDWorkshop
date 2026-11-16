using Mono.Cecil;
using Mono.Cecil.Cil;

namespace TLDWorkshop.Core.Game;

public sealed class GamePatchInspector : IGamePatchInspector
{
	private const int PreviewHeadCount = 3;
	private const int PreviewTailCount = 4;

	public PatchReport Inspect(GameInstall install)
	{
		IReadOnlyList<PatchTarget> targets = PatchCatalog.For(install.Branch);
		bool loaderPresent = File.Exists(Path.Combine(install.ManagedDirectory, PatchCatalog.LoaderAssemblyFileName));
		List<PatchTargetReport> reports = InspectAssembly(install.GameAssemblyPath, targets);

		return new PatchReport
		{
			Branch = install.Branch,
			State = DetermineState(reports),
			LoaderPresent = loaderPresent,
			Targets = reports,
		};
	}

	internal static List<PatchTargetReport> InspectAssembly(string assemblyPath, IReadOnlyList<PatchTarget> targets)
	{
		// Reading from memory means the game's own dll is never locked while it is being looked at.
		using MemoryStream stream = new(File.ReadAllBytes(assemblyPath));
		using ModuleDefinition module = ModuleDefinition.ReadModule(stream);

		List<PatchTargetReport> reports = new();

		foreach (PatchTarget target in targets)
		{
			reports.Add(InspectTarget(module, target));
		}

		return reports;
	}

	private static PatchTargetReport InspectTarget(ModuleDefinition module, PatchTarget target)
	{
		MethodDefinition? method = PatchIl.FindMethod(module, target);

		if (method is null)
		{
			return new PatchTargetReport { Target = target };
		}

		IList<Instruction> instructions = method.Body.Instructions;
		Instruction last = instructions[instructions.Count - 1];

		// Matching anywhere in the body means a patch is still recognised if it was applied at a different position by an older client.
		bool patched = instructions.Any(instruction => PatchIl.IsLoaderCall(instruction, target.LoaderMethodName));

		int branchesToLast = 0;

		foreach (Instruction instruction in instructions)
		{
			if (ReferenceEquals(instruction.Operand, last) || (instruction.Operand is Instruction[] switchTargets && switchTargets.Contains(last)))
			{
				branchesToLast++;
			}
		}

		return new PatchTargetReport
		{
			Target = target,
			MethodFound = true,
			IsPatched = patched,
			InstructionCount = instructions.Count,
			ReturnCount = instructions.Count(instruction => instruction.OpCode == OpCodes.Ret),
			BranchesToFinalInstruction = branchesToLast,
			Preview = BuildPreview(instructions),
		};
	}

	private static List<string> BuildPreview(IList<Instruction> instructions)
	{
		List<string> lines = new();

		if (instructions.Count <= PreviewHeadCount + PreviewTailCount)
		{
			lines.AddRange(instructions.Select(instruction => instruction.ToString()));
			return lines;
		}

		lines.AddRange(instructions.Take(PreviewHeadCount).Select(instruction => instruction.ToString()));
		lines.Add("...");
		lines.AddRange(instructions.Skip(instructions.Count - PreviewTailCount).Select(instruction => instruction.ToString()));

		return lines;
	}

	private static PatchState DetermineState(IReadOnlyList<PatchTargetReport> reports)
	{
		if (reports.Any(report => !report.MethodFound))
		{
			return PatchState.Incompatible;
		}

		int patchedCount = reports.Count(report => report.IsPatched);

		if (patchedCount == 0)
		{
			return PatchState.Unpatched;
		}

		return patchedCount == reports.Count ? PatchState.Patched : PatchState.PartiallyPatched;
	}
}
