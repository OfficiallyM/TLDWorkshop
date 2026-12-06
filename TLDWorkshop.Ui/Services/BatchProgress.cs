using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Ui.Services;

// Makes each mod of a batch show up as one step of the whole batch, whatever steps the mod's own install reports.
// Forwards straight to the runner's progress, which already posts to the UI thread, so this must not capture a context of its own.
public sealed class BatchProgress : IProgress<OperationProgress>
{
	private readonly IProgress<OperationProgress> _inner;
	private readonly int _step;
	private readonly int _stepCount;

	public BatchProgress(IProgress<OperationProgress> inner, int step, int stepCount)
	{
		_inner = inner;
		_step = step;
		_stepCount = stepCount;
	}

	public void Report(OperationProgress value)
	{
		_inner.Report(value with { Step = _step, StepCount = _stepCount });
	}
}
