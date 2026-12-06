namespace TLDWorkshop.Cli;

internal static class ConsoleTable
{
	// Each column is as wide as its longest value, because slugs and versions have no useful upper length and a fixed width goes crooked as soon as one is longer.
	public static void Write(IReadOnlyList<string[]> rows)
	{
		if (rows.Count == 0)
		{
			return;
		}

		int[] widths = Enumerable.Range(0, rows[0].Length)
			.Select(column => rows.Max(row => row[column].Length))
			.ToArray();

		foreach (string[] row in rows)
		{
			string line = string.Join("  ", row.Select((value, column) => value.PadRight(widths[column])));

			Console.WriteLine(line.TrimEnd());
		}
	}
}
