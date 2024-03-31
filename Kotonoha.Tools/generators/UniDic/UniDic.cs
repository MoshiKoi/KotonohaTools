using Kotonoha.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Kotonoha.Tools;

static class UniDic
{
    static char ToHiragana(char katakana)
        => (int)katakana switch
        {
            >= 0x30A1 and <= 0x30F6 => (char)(katakana - 0x0060),
            0x30FB => '・',
            0x30FC => 'ー',
            _ => throw new ArgumentOutOfRangeException(nameof(katakana)),
        };

    static string ToHiragana(string katakana) => string.Concat(katakana.Select(ToHiragana));

    static readonly Func<KotonohaContext, string, string, int, int> SetAccent =
        EF.CompileQuery((KotonohaContext context, string term, string hiragana, int accentNumber) =>
            context.Entries
                .Where(entry => entry.Forms.Any(form => form.Form == term))
                .SelectMany(entry => entry.Readings)
                .Where(reading => reading.Reading == hiragana && (reading.Restrict == null || reading.Restrict == term))
                .ExecuteUpdate(setters => setters.SetProperty(reading => reading.Pitch, accentNumber)));

    static async Task<Dictionary<(string, string), List<int>>> ParseLexFile(FileInfo lexFile)
    {
        using var reader = new StreamReader(lexFile.FullName);

        var startTime = DateTime.Now;
        var lines = 0;

        Dictionary<(string, string), List<int>> accents = [];

        while (await reader.ReadLineAsync() is string line)
        {
            ++lines;
            var parts = line.Split(',')
                .Select(part => part.Trim())
                .ToArray();

            // https://clrd.ninjal.ac.jp/unidic/UNIDIC_manual.pdf

            var term = parts[0];
            var lemma = parts[11];
            var kana = parts[24];
            var aType = parts[28];

            if (term == lemma && int.TryParse(aType, out var accentNumber))
            {
                // `kana` technically may differ from the pronunciation because of historical orthography
                // E.g. 思ふ is read as おもう but kana=オモフ
                // This does not result in incorrect data, since we check that it must actually match the reading
                // `pron` would be more useful, but it is written with chouonpu and not easily matched with the JMdict readings
                // E.g. おはよう has pron=オハヨー and we would need to figure out that the chouonpu is う and not お
                string hiragana = ToHiragana(kana);
                if (accents.TryGetValue((term, hiragana), out var list))
                {
                    list.Add(accentNumber);
                }
                else
                {
                    accents[(term, hiragana)] = [accentNumber];
                }
            }
        }

        {
            var endTime = DateTime.Now;
            var seconds = (endTime - startTime).TotalSeconds;
            Console.WriteLine($"{lines} lines in {seconds} seconds ({lines / seconds} lines/sec)");
            Console.WriteLine($"{accents.Count} total entries");
        }

        return accents;
    }

    public static async Task Parse(FileInfo lexFile, FileInfo outFile)
    {
        var startTime = DateTime.Now;

        var accents = await ParseLexFile(lexFile);

        var options = ContextUtils.SqliteFileOptions<KotonohaContext>(outFile.FullName);
        var pooledDbContextFactory = new PooledDbContextFactory<KotonohaContext>(options);

        int entriesCount = 0;
        int entriesCountTotal = accents.Count;

        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = -1 };
        await Parallel.ForEachAsync(accents.Chunk(100), parallelOptions, async (list, cancellationToken) =>
        {
            var taskStartTime = DateTime.Now;
            using var context = await pooledDbContextFactory.CreateDbContextAsync(cancellationToken);

            foreach (var ((term, hiragana), accentNumbers) in list)
            {
                // TODO: Multiple accents
                var accent = accentNumbers.First();
                var reading = await context.Entries
                    .Where(entry => entry.Forms.Any(form => form.Form == term))
                    .AsNoTracking()
                    .SelectMany(entry => entry.Readings)
                    .Where(reading => reading.Reading == hiragana && (reading.Restrict == null || reading.Restrict == term))
                    .FirstOrDefaultAsync(cancellationToken);

                if (reading != null)
                {
                    context.Readings.Find(reading.EntryReadingId)!.Pitch = accent;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            entriesCount += list.Length;
            var seconds = (DateTime.Now - taskStartTime).TotalSeconds;
            var totalSeconds = (DateTime.Now - startTime).TotalSeconds;
            var estimate = (entriesCountTotal - entriesCount) / entriesCount * totalSeconds;
            Console.WriteLine($"Task finished in {seconds} seconds ({entriesCount} / {entriesCountTotal}) (Est. {estimate} seconds remaining)");
        });

        Console.WriteLine($"Finished in {(DateTime.Now - startTime).TotalSeconds} seconds");
    }
}