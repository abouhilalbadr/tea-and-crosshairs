using System.Collections.Generic;
using System.Linq;
using SniperGame.Mission;

namespace SniperGame.UI
{
    /// <summary>One page of the journal book: a heading line, a title, the words and any stamps.</summary>
    public class BookPage
    {
        public string date = "";
        public string title = "";
        public string body = "";
        public List<Stamp> stamps = new List<Stamp>();
    }

    /// <summary>
    /// Turns the saved journal into book pages: a first page with a short summary, one page per
    /// contract in the order they were played, then one page per curiosity spotted, and once the story
    /// is finished, the epilogue.
    /// </summary>
    public static class JournalBookPages
    {
        public static List<BookPage> Build(List<JournalPage> entries) => Build(entries, null, null, null);

        /// <summary>The closing page, after the last chapter: where the story leaves you.</summary>
        public static BookPage Epilogue => new BookPage
        {
            date = "Epilogue",
            title = "The last page",
            body = "One by one: the courier, the shipments, the man at the hotel, the money, the names, the dealer. " +
                   "And last of all, on the dam, the Broker himself.\n" +
                   "Mara left a note under the teacup: \"Same time tomorrow? There's always someone new on the old street.\"\n" +
                   "The daily contracts carry on, one a day, whenever you'd like a quiet hour."
        };

        /// <summary>Facing the epilogue: a quiet thank-you to close the book.</summary>
        public static BookPage Thanks => new BookPage
        {
            date = "Tea & Crosshairs",
            title = "Thank you for playing",
            body = "Eight chapters, one cup of tea at a time.\n" +
                   "The kettle's still warm, the rooftop's still there, and the town will be going about its day tomorrow."
        };

        /// <param name="curiosities">Ids of the curiosities found, in the order they were found.</param>
        /// <param name="dates">When each was found (same order; may be shorter).</param>
        /// <param name="storyComplete">The last chapter is done: the book closes with the epilogue.</param>
        public static List<BookPage> Build(List<JournalPage> entries, IList<string> curiosities, IList<string> dates, CuriosityCatalog catalog,
            bool storyComplete = false)
        {
            curiosities ??= new List<string>();
            var book = new List<BookPage> { Cover(entries, curiosities.Count, catalog != null ? catalog.entries.Length : 0, storyComplete) };
            foreach (var entry in entries)
            {
                string when = string.IsNullOrEmpty(entry.difficulty) ? entry.date : $"{entry.date} · {entry.difficulty}";
                book.Add(new BookPage
                {
                    date = when,
                    title = entry.levelTitle,
                    body = JournalScreen.Describe(entry),
                    stamps = entry.stamps ?? new List<Stamp>()
                });
            }

            for (int i = 0; i < curiosities.Count; i++)
            {
                var found = catalog != null ? catalog.Find(curiosities[i]) : null;
                string when = dates != null && i < dates.Count ? dates[i] : "";
                string place = found != null ? found.place : "";
                book.Add(new BookPage
                {
                    date = string.Join(" · ", new[] { "Curiosity", place, when }.Where(s => !string.IsNullOrEmpty(s))),
                    title = found != null ? found.title : curiosities[i],
                    body = found != null ? found.note : ""
                });
            }
            if (storyComplete)
            {
                // The book opens on its latest pages, so this spread is what you see first
                book.Add(Epilogue);
                book.Add(Thanks);
            }
            return book;
        }

        static BookPage Cover(List<JournalPage> entries, int curiositiesFound, int curiositiesTotal, bool storyComplete)
        {
            var cover = new BookPage { date = "Tea & Crosshairs", title = "Field journal" };
            var lines = new List<string>();
            if (entries.Count == 0)
            {
                lines.Add("No contracts yet.\nYour first contract will start the journal.");
            }
            else
            {
                int finished = entries.Count(e => e.targetDown);
                int stamps = entries.Sum(e => e.stamps?.Count(s => s != Stamp.Messy) ?? 0);
                string contracts = entries.Count == 1 ? "1 contract" : $"{entries.Count} contracts";
                lines.Add($"{contracts} written up, {finished} finished.");
                lines.Add($"{stamps} stamps collected.");
            }
            if (curiositiesTotal > 0)
                lines.Add($"{curiositiesFound} of {curiositiesTotal} curiosities spotted.");
            else if (curiositiesFound > 0)
                lines.Add($"{curiositiesFound} curiosities spotted.");
            if (entries.Count > 0) lines.Add($"First page: {entries[0].date}.");
            if (storyComplete) lines.Add("The story is complete.");
            cover.body = string.Join("\n", lines);
            return cover;
        }
    }
}
