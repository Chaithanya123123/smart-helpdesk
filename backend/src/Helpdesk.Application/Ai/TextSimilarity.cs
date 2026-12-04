using System.Text.RegularExpressions;

namespace Helpdesk.Application.Ai;

/// <summary>
/// Cheap, dependency-free similarity (Jaccard over word sets) used to find
/// resolved tickets that look like a new one. Good enough for a few thousand
/// tickets; a real system would move to embeddings + a vector index.
/// </summary>
public static partial class TextSimilarity
{
    private static readonly HashSet<string> StopWords =
    [
        "the", "a", "an", "and", "or", "is", "are", "to", "of", "in", "on", "for", "my", "i",
        "it", "not", "with", "can", "cant", "cannot", "be", "at", "this", "that", "me", "we",
        "our", "from", "when", "after", "please", "help", "issue", "problem", "does", "doesnt",
    ];

    public static HashSet<string> Tokenize(string text) =>
        WordRegex().Matches(text.ToLowerInvariant())
            .Select(m => m.Value.Replace("'", string.Empty, StringComparison.Ordinal))
            .Where(w => w.Length > 2 && !StopWords.Contains(w))
            .ToHashSet();

    public static double Jaccard(IReadOnlySet<string> a, IReadOnlySet<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var intersection = a.Count(b.Contains);
        return intersection / (double)(a.Count + b.Count - intersection);
    }

    [GeneratedRegex(@"[a-z0-9']+")]
    private static partial Regex WordRegex();
}
