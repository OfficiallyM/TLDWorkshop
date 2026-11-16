namespace TLDWorkshop.Core.Game;

public sealed class PatchTargetReport
{
	public PatchTarget Target { get; init; } = new();

	public bool MethodFound { get; init; }

	public bool IsPatched { get; init; }

	public int InstructionCount { get; init; }

	public int ReturnCount { get; init; }

	public int BranchesToFinalInstruction { get; init; }

	public IReadOnlyList<string> Preview { get; init; } = Array.Empty<string>();
}
