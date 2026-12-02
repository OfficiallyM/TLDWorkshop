using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Catalog;

public static class ModSearch
{
	private const int NameStartsWithRank = 0;
	private const int NameContainsRank = 1;
	private const int SlugOrAuthorRank = 2;
	private const int DescriptionOrCategoryRank = 3;
	private const int NoMatch = -1;

	// Every word in the query has to match something, and mods whose name matches come before ones that only mention it in the description.
	// With no query the result is every mod in the category, by name.
	public static IReadOnlyList<ManifestModDto> Filter(IEnumerable<ManifestModDto> mods, string? query, string? category)
	{
		IEnumerable<ManifestModDto> candidates = mods;

		if (!string.IsNullOrWhiteSpace(category))
		{
			candidates = candidates.Where(mod => string.Equals(mod.Category, category, StringComparison.OrdinalIgnoreCase));
		}

		string[] terms = (query ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

		if (terms.Length == 0)
		{
			return candidates.OrderBy(mod => mod.Name, StringComparer.OrdinalIgnoreCase).ToList();
		}

		List<(ManifestModDto Mod, int Rank)> hits = new();

		foreach (ManifestModDto mod in candidates)
		{
			int rank = Rank(mod, terms);

			if (rank != NoMatch)
			{
				hits.Add((mod, rank));
			}
		}

		return hits
			.OrderBy(hit => hit.Rank)
			.ThenBy(hit => hit.Mod.Name, StringComparer.OrdinalIgnoreCase)
			.Select(hit => hit.Mod)
			.ToList();
	}

	public static IReadOnlyList<string> Categories(IEnumerable<ManifestModDto> mods)
	{
		return mods
			.Select(mod => mod.Category)
			.Where(category => !string.IsNullOrWhiteSpace(category))
			.Select(category => category!)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.OrderBy(category => category, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private static int Rank(ManifestModDto mod, string[] terms)
	{
		int total = 0;

		foreach (string term in terms)
		{
			int rank = RankTerm(mod, term);

			if (rank == NoMatch)
			{
				return NoMatch;
			}

			total += rank;
		}

		return total;
	}

	private static int RankTerm(ManifestModDto mod, string term)
	{
		if (mod.Name.StartsWith(term, StringComparison.OrdinalIgnoreCase))
		{
			return NameStartsWithRank;
		}

		if (mod.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
		{
			return NameContainsRank;
		}

		if (mod.Slug.Contains(term, StringComparison.OrdinalIgnoreCase) || mod.Authors.Any(author => author.Contains(term, StringComparison.OrdinalIgnoreCase)))
		{
			return SlugOrAuthorRank;
		}

		if (mod.Description.Contains(term, StringComparison.OrdinalIgnoreCase) || (mod.Category?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
		{
			return DescriptionOrCategoryRank;
		}

		return NoMatch;
	}
}
