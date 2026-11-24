namespace TLDWorkshop.Core.Settings;

public sealed record SettingResult
{
	public bool Succeeded { get; init; }

	// Worded so it can be shown to the user as it is.
	public string? Error { get; init; }

	public static SettingResult Success()
	{
		return new SettingResult { Succeeded = true };
	}

	public static SettingResult Failure(string error)
	{
		return new SettingResult { Error = error };
	}
}
