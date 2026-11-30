using System.Text;
using Microsoft.Data.Sqlite;

namespace Pasto.Windows;

internal sealed record LookupDefinition(string Label, string Text);
internal sealed record PreviewLookupResult(string Source, IReadOnlyList<LookupDefinition> Definitions);

internal static class PreviewLookupDictionary
{
    internal const int MaxTermLength = 128;

    private static readonly string[] PartsOfSpeech = ["名词", "动词", "形容词", "副词"];
    private static readonly (int Pos, string Ending, string Replacement)[] Inflections =
    [
        (0, "s", ""), (0, "ses", "s"), (0, "xes", "x"), (0, "zes", "z"),
        (0, "ches", "ch"), (0, "shes", "sh"), (0, "men", "man"), (0, "ies", "y"),
        (1, "s", ""), (1, "ies", "y"), (1, "es", "e"), (1, "es", ""),
        (1, "ed", "e"), (1, "ed", ""), (1, "ing", "e"), (1, "ing", ""),
        (2, "er", ""), (2, "est", ""), (2, "er", "e"), (2, "est", "e")
    ];

    internal static Task<PreviewLookupResult> ReadAsync(string term, CancellationToken token) =>
        Task.Run(() => Read(term, token), token);

    private static PreviewLookupResult Read(string term, CancellationToken token)
    {
        var chinese = term.EnumerateRunes().Any(rune =>
            rune.Value is >= 0x3400 and <= 0x9FFF or >= 0xF900 and <= 0xFAFF or >= 0x20000 and <= 0x323AF);
        var source = chinese ? "CC-CEDICT" : "WordNet 3.1";
        if (term.Length > MaxTermLength || !term.EnumerateRunes().Any(Rune.IsLetterOrDigit))
            return new(source, []);

        var key = string.Join(' ', term.Normalize(NormalizationForm.FormKC).Replace('’', '\'').ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(AppContext.BaseDirectory, "Dictionary", chinese ? "chinese.sqlite" : "english.sqlite"),
            Mode = SqliteOpenMode.ReadOnly
        };
        using var connection = new SqliteConnection(settings.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        var termParameter = command.Parameters.AddWithValue("$term", key);
        var definitions = new List<LookupDefinition>();
        if (chinese)
        {
            command.CommandText = """
                SELECT e.reading, e.gloss FROM word w JOIN entry e USING (id)
                WHERE w.term = $term ORDER BY e.id
                """;
            token.ThrowIfCancellationRequested();
            using var rows = command.ExecuteReader();
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                definitions.Add(new(rows.GetString(0), rows.GetString(1).Replace("/", " · ")));
            }
            return new(source, definitions);
        }

        command.CommandText = """
            SELECT w.pos, s.gloss FROM word w JOIN sense s USING (pos, id)
            WHERE w.term = $term ORDER BY w.pos, w.rank
            """;
        ReadEnglish(command, definitions, token);
        if (definitions.Count > 0) return new(source, definitions);

        command.CommandText = """
            SELECT w.pos, s.gloss FROM exception e
            JOIN word w ON w.term = e.lemma AND w.pos = e.pos JOIN sense s ON s.pos = w.pos AND s.id = w.id
            WHERE e.term = $term ORDER BY w.pos, w.term, w.rank
            """;
        ReadEnglish(command, definitions, token);
        if (definitions.Count > 0) return new(source, definitions);

        command.CommandText = """
            SELECT w.pos, s.gloss FROM word w JOIN sense s USING (pos, id)
            WHERE w.term = $term AND w.pos = $pos ORDER BY w.rank
            """;
        var positionParameter = command.Parameters.AddWithValue("$pos", 0);
        foreach (var (pos, ending, replacement) in Inflections)
        {
            if (!key.EndsWith(ending, StringComparison.Ordinal) || key.Length <= ending.Length) continue;
            termParameter.Value = key[..^ending.Length] + replacement;
            positionParameter.Value = pos;
            ReadEnglish(command, definitions, token);
        }
        return new(source, definitions);
    }

    private static void ReadEnglish(SqliteCommand command, List<LookupDefinition> definitions, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var rows = command.ExecuteReader();
        while (rows.Read())
        {
            token.ThrowIfCancellationRequested();
            definitions.Add(new(PartsOfSpeech[rows.GetInt32(0)], rows.GetString(1)));
        }
    }
}
