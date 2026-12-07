namespace TLDWorkshop.Ui.ViewModels;

public enum BrowseFilterKind
{
	All,
	NotInstalled,
	Installed,
	Updates,
}

// One choice in the Browse screen's installed-state dropdown.
public sealed record BrowseFilter(string Label, BrowseFilterKind Kind)
{
	public override string ToString() => Label;
}

public enum BrowseSortKind
{
	Name,
	Updated,
}

// One choice in the sort dropdown.
public sealed record BrowseSort(string Label, BrowseSortKind Kind)
{
	public override string ToString() => Label;
}

// One choice in the category dropdown. A null category means all of them.
public sealed record CategoryFilter(string Label, string? Category)
{
	public override string ToString() => Label;
}
