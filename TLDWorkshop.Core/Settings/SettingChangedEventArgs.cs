namespace TLDWorkshop.Core.Settings;

public sealed class SettingChangedEventArgs : EventArgs
{
	public SettingChangedEventArgs(ISettingDefinition definition)
	{
		Definition = definition;
	}

	public ISettingDefinition Definition { get; }
}
