using TLDWorkshop.Core.Api;

namespace TLDWorkshop.Core.Install;

public sealed record OperationProgress
{
	// What is happening now, for example "Installing Some Mod", worded so a UI can show it as it is.
	public required string Label { get; init; }

	// One-based position within the operation, so a multi-step install can show step 2 of 5.
	public int Step { get; init; } = 1;

	public int StepCount { get; init; } = 1;

	// Only set while the step is downloading, because the other parts of a step have no byte count to report.
	public DownloadProgress? Download { get; init; }
}
