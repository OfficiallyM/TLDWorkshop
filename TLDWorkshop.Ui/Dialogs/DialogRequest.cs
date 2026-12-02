namespace TLDWorkshop.Ui.Dialogs;

public sealed record DialogRequest
{
	public required string Title { get; init; }

	public required string Message { get; init; }

	// Shown as a list under the message, for example the mods that would be installed.
	public IReadOnlyList<string> Lines { get; init; } = Array.Empty<string>();

	// Selectable monospace text, for what a person would want to copy into a bug report.
	public string? Details { get; init; }

	public string? CheckBoxText { get; init; }

	public required IReadOnlyList<DialogButtonSpec> Buttons { get; init; }

	// The button that Escape presses, and that answers the dialog if its operation is cancelled, so it should be the safe one.
	public required int CancelIndex { get; init; }
}
