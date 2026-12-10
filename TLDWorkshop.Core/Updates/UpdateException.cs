namespace TLDWorkshop.Core.Updates;

public sealed class UpdateException : Exception
{
	public UpdateException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
