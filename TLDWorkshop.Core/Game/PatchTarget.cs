namespace TLDWorkshop.Core.Game;

public sealed class PatchTarget
{
	public string TypeName { get; init; } = string.Empty;

	public string MethodName { get; init; } = string.Empty;

	public string LoaderMethodName { get; init; } = string.Empty;

	public PatchPosition Position { get; init; }
}
