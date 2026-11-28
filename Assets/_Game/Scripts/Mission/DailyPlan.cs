using System;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Today's daily contract, worked out from the date alone: the same target all day, a new one
    /// tomorrow. Gives a name, a clearly visible outfit (a strong jacket colour and maybe a hat), and
    /// picks which of the street's regulars it is. No Unity objects, so it's easy to test.
    /// </summary>
    public class DailyPlan
    {
        static readonly string[] FirstNames =
            { "Odile", "Bastien", "Margot", "Felix", "Ines", "Hugo", "Clara", "Anton", "Lena", "Oskar", "Rosa", "Emil" };
        static readonly string[] LastNames =
            { "Varga", "Lindqvist", "Moreau", "Brandt", "Costa", "Novak", "Keller", "Dupuis", "Ahlberg", "Ferro" };

        // Strong colours, easy to tell apart from the street's soft pastel outfits
        static readonly (string name, Color color)[] Jackets =
        {
            ("Mustard coat", new Color(0.85f, 0.62f, 0.12f)),
            ("Green raincoat", new Color(0.18f, 0.55f, 0.30f)),
            ("Navy jacket", new Color(0.12f, 0.18f, 0.42f)),
            ("Plum coat", new Color(0.45f, 0.16f, 0.38f)),
            ("Orange anorak", new Color(0.92f, 0.42f, 0.10f)),
            ("Teal jacket", new Color(0.08f, 0.50f, 0.52f)),
            ("Red jumper", new Color(0.78f, 0.16f, 0.14f))
        };

        static readonly (string name, Color color)[] Hats =
        {
            ("black cap", new Color(0.08f, 0.08f, 0.09f)),
            ("white sun hat", new Color(0.95f, 0.94f, 0.90f)),
            ("grey flat cap", new Color(0.45f, 0.45f, 0.48f))
        };

        public string DateKey { get; private set; }
        public int Seed { get; private set; }
        public string TargetName { get; private set; }
        public string JacketName { get; private set; }
        public Color JacketColor { get; private set; }
        public Color TrousersColor { get; private set; } = new Color(0.20f, 0.20f, 0.24f);
        /// <summary>Empty when today's target wears no hat.</summary>
        public string HatName { get; private set; } = "";
        public Color HatColor { get; private set; }
        public bool WearsHat => HatName.Length > 0;

        /// <summary>The day as the save file stores it, e.g. "2026-10-28".</summary>
        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd");

        public static DailyPlan For(DateTime date)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var random = new System.Random(seed);
            var plan = new DailyPlan { DateKey = Key(date), Seed = seed };
            plan.TargetName = $"{FirstNames[random.Next(FirstNames.Length)]} {LastNames[random.Next(LastNames.Length)]}";
            var jacket = Jackets[random.Next(Jackets.Length)];
            plan.JacketName = jacket.name;
            plan.JacketColor = jacket.color;
            int hat = random.Next(Hats.Length + 1); // one chance in four of no hat
            if (hat < Hats.Length)
            {
                plan.HatName = Hats[hat].name;
                plan.HatColor = Hats[hat].color;
            }
            return plan;
        }

        /// <summary>Which of the street's regulars is today's target (0 to count - 1).</summary>
        public int PickPerson(int count) => count <= 0 ? 0 : new System.Random(Seed * 31 + 7).Next(count);

        /// <summary>The dossier line: "Mustard coat, black cap. Stops at the kiosk for about 18 s every lap."</summary>
        public string Describe(string stopPlace, float stopSeconds) =>
            $"{JacketName}, {(WearsHat ? HatName : "no hat")}. Stops at {stopPlace} for about {Mathf.RoundToInt(stopSeconds)} s every lap.";
    }
}
