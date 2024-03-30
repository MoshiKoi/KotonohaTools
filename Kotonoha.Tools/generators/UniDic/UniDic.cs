using System.Collections.ObjectModel;
using Kotonoha.Data;
using Microsoft.EntityFrameworkCore;

namespace Kotonoha.Tools;

static class UniDic
{
    static char ToHiragana(char katakana)
        => 0x30A1 <= katakana && katakana <= 0x30F6
            ? (char)(katakana - 0x0060)
            : throw new ArgumentOutOfRangeException(nameof(katakana));

    static string ToHiragana(string katakana) => string.Concat(katakana.Select(ToHiragana));

    public static async Task Parse(FileInfo lexFile, FileInfo licenceFile, FileInfo outFile)
    {
        using var context = ContextUtils.CreateKotonohaContext(outFile.FullName);
        await context.Database.EnsureCreatedAsync();

        var citation = new Citation
        {
            Name = "UniDic",
            Description = await File.ReadAllTextAsync(licenceFile.FullName)
        };

        context.Citations.Add(citation);
        context.SaveChanges();

        using var reader = new StreamReader(lexFile.FullName);

        var startTime = DateTime.Now;
        var lines = 0;
        var numEntries = 0;
        while (await reader.ReadLineAsync() is string line)
        {
            ++lines;
            var parts = line.Split(',')
                .Select(part => part.Trim())
                .ToArray();

            // https://clrd.ninjal.ac.jp/unidic/faq.html

            var features = new UniDicFeatures(parts);

            if (int.TryParse(features.aType, out var accentNumber))
            {
                // `kana` technically may differ from the pronunciation because of historical orthography
                // E.g. 思ふ is read as おもう but kana=オモフ
                // This does not result in incorrect data, since we check that it must actually match the reading
                // `pron` would be more useful, but it is written with chouonpu and not easily matched with the JMdict readings
                // E.g. おはよう has pron=オハヨー and we would need to figure out that the chouonpu is う and not お

                string reading;
                try
                {
                    reading = ToHiragana(features.kana);
                }
                catch (ArgumentOutOfRangeException)
                {
                    // Console.Error.WriteLine($"Failed to convert {kana} ({term}) (unhandled character)");
                    continue;
                }


                foreach (var entryForm in context.Forms.Where(form => form.Form == features.term))
                {
                    var readingEntry = context.Readings
                        .Where(entry => entry.EntryId == entryForm.EntryId && entry.Reading == reading)
                        .FirstOrDefault();

                    // TODO: Check for restrict

                    if (readingEntry != null)
                    {
                        // Console.WriteLine($"Found {entryForm.Form}/{readingEntry.Reading}");
                        readingEntry.Pitch = accentNumber;
                        ++numEntries;

                        if (numEntries % 100 == 0)
                        {
                            await context.SaveChangesAsync();

                            var seconds = DateTime.Now.Subtract(startTime).TotalSeconds;

                            Console.WriteLine($"{numEntries} ({lines}, {lines / seconds} lines/sec)");
                        }
                    }
                    else
                    {
                        // Console.WriteLine($"No entry found for {term}/{reading}");
                    }
                }
            }
        }

        context.SaveChanges();
        Console.WriteLine($"{numEntries}");
    }
}