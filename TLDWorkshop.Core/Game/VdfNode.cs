namespace TLDWorkshop.Core.Game;

internal sealed class VdfNode
{
	public string Name { get; }

	public string? Value { get; }

	public IReadOnlyList<VdfNode> Children { get; }

	public VdfNode(string name, string? value, IReadOnlyList<VdfNode> children)
	{
		Name = name;
		Value = value;
		Children = children;
	}

	public VdfNode? Child(string name)
	{
		return Children.FirstOrDefault(child => string.Equals(child.Name, name, StringComparison.OrdinalIgnoreCase));
	}
}
