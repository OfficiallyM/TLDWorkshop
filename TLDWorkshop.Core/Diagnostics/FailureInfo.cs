namespace TLDWorkshop.Core.Diagnostics;

public sealed record FailureInfo
{
	public required int ExitCode { get; init; }

	// Worded so it can be shown to the user as it is.
	public required string Message { get; init; }

	// False for anything the client did not anticipate, so a caller knows to show more detail than the message.
	public bool IsExpected { get; init; } = true;
}
