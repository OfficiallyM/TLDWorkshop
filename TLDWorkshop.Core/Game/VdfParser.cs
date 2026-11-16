using System.Text;

namespace TLDWorkshop.Core.Game;

internal static class VdfParser
{
	public static VdfNode Parse(string text)
	{
		int position = 0;
		List<VdfNode> nodes = ParseNodes(text, ref position, isRoot: true);

		return new VdfNode(string.Empty, null, nodes);
	}

	private static List<VdfNode> ParseNodes(string text, ref int position, bool isRoot)
	{
		List<VdfNode> nodes = new();

		while (true)
		{
			SkipTrivia(text, ref position);

			if (position >= text.Length)
			{
				if (isRoot)
				{
					return nodes;
				}

				throw new InvalidDataException("Unexpected end of text inside a block.");
			}

			if (text[position] == '}')
			{
				if (isRoot)
				{
					throw new InvalidDataException($"Unexpected '}}' at position {position}.");
				}

				position++;
				return nodes;
			}

			string name = ReadString(text, ref position);

			SkipTrivia(text, ref position);

			if (position < text.Length && text[position] == '{')
			{
				position++;
				nodes.Add(new VdfNode(name, null, ParseNodes(text, ref position, isRoot: false)));
				continue;
			}

			nodes.Add(new VdfNode(name, ReadString(text, ref position), Array.Empty<VdfNode>()));
		}
	}

	private static void SkipTrivia(string text, ref int position)
	{
		while (position < text.Length)
		{
			if (char.IsWhiteSpace(text[position]))
			{
				position++;
			}
			else if (text[position] == '/' && position + 1 < text.Length && text[position + 1] == '/')
			{
				while (position < text.Length && text[position] != '\n')
				{
					position++;
				}
			}
			else
			{
				return;
			}
		}
	}

	private static string ReadString(string text, ref int position)
	{
		if (position < text.Length && text[position] == '"')
		{
			return ReadQuoted(text, ref position);
		}

		int start = position;

		// Unquoted values are legal in the format, and stopping at braces and quotes keeps a stray one from being swallowed into a value.
		while (position < text.Length && !char.IsWhiteSpace(text[position]) && text[position] is not ('"' or '{' or '}'))
		{
			position++;
		}

		if (position == start)
		{
			throw new InvalidDataException($"Expected a string at position {position}.");
		}

		return text.Substring(start, position - start);
	}

	private static string ReadQuoted(string text, ref int position)
	{
		position++;

		StringBuilder builder = new();

		while (position < text.Length)
		{
			char current = text[position++];

			if (current == '"')
			{
				return builder.ToString();
			}

			if (current != '\\' || position >= text.Length)
			{
				builder.Append(current);
				continue;
			}

			char escaped = text[position++];

			switch (escaped)
			{
				case 'n':
					builder.Append('\n');
					break;

				case 't':
					builder.Append('\t');
					break;

				case '\\':
				case '"':
					builder.Append(escaped);
					break;

				default:
					builder.Append('\\').Append(escaped);
					break;
			}
		}

		throw new InvalidDataException("Unterminated quoted string.");
	}
}
