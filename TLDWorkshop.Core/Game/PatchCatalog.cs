namespace TLDWorkshop.Core.Game;

internal static class PatchCatalog
{
	public const string LoaderAssemblyFileName = "TLDLoader.dll";
	public const string LoaderTypeName = "TLDLoader.ModLoader";

	private const string InitMethodName = "InitMainMenu";
	private const string DatabaseInitMethodName = "dbInit";

	public static IReadOnlyList<PatchTarget> For(GameBranch branch)
	{
		return branch switch
		{
			// The beta build has no item database hook, and its menu entry point has a different name.
			GameBranch.Beta => new[]
			{
				new PatchTarget { TypeName = "menuhandler", MethodName = "FStart", LoaderMethodName = InitMethodName, Position = PatchPosition.Start },
			},

			_ => new[]
			{
				new PatchTarget { TypeName = "mainmenuscript", MethodName = "Start", LoaderMethodName = InitMethodName, Position = PatchPosition.Start },
				new PatchTarget { TypeName = "itemdatabase", MethodName = "Awake", LoaderMethodName = DatabaseInitMethodName, Position = PatchPosition.End },
			},
		};
	}
}
