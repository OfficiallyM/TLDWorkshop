namespace TLDWorkshop.Core.Game;

public interface IGameProcess
{
	bool IsRunning();

	void ThrowIfRunning()
	{
		if (IsRunning())
		{
			throw new GameRunningException();
		}
	}
}
