namespace TLDWorkshop.Ui.ViewModels;

public enum InstalledFilterKind
{
	All,
	Updates,
	Dependencies,
	NotInWorkshop,
	Found,
}

// One choice in the Installed screen's dropdown.
public sealed record InstalledFilter(string Label, InstalledFilterKind Kind)
{
	public override string ToString() => Label;
}
