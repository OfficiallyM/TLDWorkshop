using TLDWorkshop.Core.Api;

namespace TLDWorkshop.Core.Install;

// Turns the byte counts of one download into reports that also say which step of the operation they belong to.
internal sealed class StepProgress : IProgress<DownloadProgress>
{
	private readonly IProgress<OperationProgress> _inner;
	private readonly string _label;
	private readonly int _step;
	private readonly int _stepCount;

	private StepProgress(IProgress<OperationProgress> inner, string label, int step, int stepCount)
	{
		_inner = inner;
		_label = label;
		_step = step;
		_stepCount = stepCount;
	}

	// The start of the step is reported straight away, so the caller hears about it even when nothing needs downloading.
	public static StepProgress? Start(IProgress<OperationProgress>? inner, string label, int step, int stepCount)
	{
		if (inner is null)
		{
			return null;
		}

		inner.Report(new OperationProgress { Label = label, Step = step, StepCount = stepCount });

		return new StepProgress(inner, label, step, stepCount);
	}

	public void Report(DownloadProgress value)
	{
		_inner.Report(new OperationProgress { Label = _label, Step = _step, StepCount = _stepCount, Download = value });
	}
}
