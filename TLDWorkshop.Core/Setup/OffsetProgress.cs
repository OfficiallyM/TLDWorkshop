using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Setup;

// Lets a nested operation report its steps as part of a longer one, so the caller sees a single count.
internal sealed class OffsetProgress : IProgress<OperationProgress>
{
	private readonly IProgress<OperationProgress> _inner;
	private readonly int _offset;
	private readonly int _total;

	private OffsetProgress(IProgress<OperationProgress> inner, int offset, int total)
	{
		_inner = inner;
		_offset = offset;
		_total = total;
	}

	public static OffsetProgress? Create(IProgress<OperationProgress>? inner, int offset, int total)
	{
		return inner is null ? null : new OffsetProgress(inner, offset, total);
	}

	public void Report(OperationProgress value)
	{
		_inner.Report(value with { Step = value.Step + _offset, StepCount = _total });
	}
}
