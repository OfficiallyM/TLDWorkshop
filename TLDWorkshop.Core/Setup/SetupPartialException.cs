namespace TLDWorkshop.Core.Setup;

// Thrown when a later step fails after an earlier one already changed something, so the caller knows what state things are in.
public sealed class SetupPartialException : Exception
{
	public SetupPartialException(string failedStep, string completedStep, string reason, Exception innerException)
		: base($"{failedStep} did not complete after {completedStep}, and that earlier step has been kept. {reason}", innerException)
	{
		FailedStep = failedStep;
		CompletedStep = completedStep;
	}

	public string FailedStep { get; }

	public string CompletedStep { get; }
}
