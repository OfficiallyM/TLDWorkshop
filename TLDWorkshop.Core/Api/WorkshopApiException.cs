using System.Net;

namespace TLDWorkshop.Core.Api;

public sealed class WorkshopApiException : Exception
{
	public WorkshopApiException(HttpStatusCode statusCode, string message)
		: base(message)
	{
		StatusCode = statusCode;
	}

	public HttpStatusCode StatusCode { get; }
}
