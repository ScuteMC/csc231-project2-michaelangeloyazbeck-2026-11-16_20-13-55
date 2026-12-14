using UnityEngine;

namespace VesperTwilightCourier
{
    // A route and its story share a permanent slot. Reordering slots would break existing stamp books.
    public sealed class Letter
    {
        public readonly string Title, Sender, Hint, Body;
        public readonly Vector2 Address;
        public readonly Vector2[] Rings;

        public Letter(string title, string sender, string hint, string body, Vector2 address, params Vector2[] rings)
        {
            Title = title;
            Sender = sender;
            Hint = hint;
            Body = body;
            Address = address;
            Rings = rings;
        }
    }

    public static class Letters
    {
        const string Key = "Vesper.Letters";
        public const int PerDistrict = 3;
        public const int Count = PerDistrict * Campaign.LevelCount;
        public static int Mask => CourierSave.GetInt(Key) & ((1 << Count) - 1);
        public static bool Found(int id) => (Mask & (1 << id)) != 0;
        public static int Recovered(int level = -1)
        {
            int bits = level < 0 ? Mask : (Mask >> (PerDistrict * level)) & 7;
            int count = 0;
            for (; bits != 0; bits &= bits - 1) count++;
            return count;
        }
        public static bool Stamp(int id)
        {
            if (id < 0 || id >= Count || Found(id)) return false;
            CourierSave.SetInt(Key, Mask | (1 << id));
            CourierSave.SetInt("Vesper.LastLetter", id);
            CourierSave.Save();
            return true;
        }
        public static int Last => Mathf.Clamp(CourierSave.GetInt("Vesper.LastLetter"), 0, Count - 1);

        public static readonly Letter[] All =
        {
            new("Two knocks", "Pip  /  Window 14", "Over the first long gap, before the first lantern.",
                "Dear night post,\n\nWhen you bring my sister back, knock twice. The latch sticks and I have to stand on the jam pot to reach it.\n\nShe is the one with the crooked hem. I did that.",
                new(39.8f, 11.3f), new Vector2(32, 8.35f)),

            new("A very small repair", "Ina  /  Roof seamstress", "Leave the second lantern by the high road.",
                "Vesper,\n\nSee the gold stitch inside your cuff? Pull it near a brass star. Let go on the upswing. I tied the other end to every roof I could reach.\n\nI would like the coat back this time. With you in it.",
                new(129.3f, 14.05f), new Vector2(120.15f, 11.4f)),

            new("Winter wages", "Orren  /  Keeper of the clock", "Above the cracked belfry roof. Open the cloak at the crest.",
                "To the Council,\n\nI stopped winding the clock two winters ago. It still strikes once each night, at the very minute we send a courier up.\n\nPlease stop paying me. Pay their families.",
                new(235.6f, 16.25f), new Vector2(224.7f, 13.85f)),

            new("Errata", "The apprentice  /  Index desk", "Swing from the Index after the first gold lock.",
                "Master,\n\nI counted the names again. The book says a thousand parcels delivered. I found a thousand signatures in the receipt column.\n\nAll of them in the same hand.",
                new(54.6f, 9.55f), new Vector2(44, 6.95f)),

            new("An unpaid fare", "Senn  /  East ferry", "Ride the ring beyond the Ferryman, above the clock blade.",
                "Pip,\n\nI saw her in the water today. Blue coat, terrible hem. I dropped the oars and went in after her.\n\nOnly a reflection. She was somewhere above me, in the light.",
                new(211.95f, 23.2f), new Vector2(201, 20.45f)),

            new("The bell rope", "Malakor  /  In the ledger binding", "Parry the diving hunter. Catch both stars above the torn pages.",
                "To the next one,\n\nI chained the gate. I broke the stairs. You climbed anyway.\n\nThe bell rope runs all the way from the Crown to her wrist. If she lets go, who catches the sun?",
                new(304f, 31.6f), new Vector2(280.15f, 23.55f), new Vector2(292.4f, 29.05f)),

            new("One voice", "Nell  /  A torn piece of lining", "Above the first singing bell. Save your dash for the crest.",
                "Little Pip,\n\nI know you are waiting up. When the bells ring, put your palm against the glass. I have been trying to knock but there are so many of us.\n\nListen for two, close together.",
                new(95.85f, 8.2f), new Vector2(84, 5.9f)),

            new("First shift", "Vespera  /  Year one", "Two swings above the Fallen Choir, before the sky well.",
                "To my relief,\n\nIt is warm in here. You can see every kitchen in the city. All those little squares of yellow.\n\nThey promised someone would take over in the morning. Will you bring me a pear?",
                new(328.4f, 19.4f), new Vector2(305, 11.45f), new Vector2(317, 17.05f)),

            new("No fixed address", "Vespera  /  The last shift", "Three stars after the headwind. Catch each one on the rise.",
                "Whoever is coming,\n\nI have forgotten how to open my hand. I have been holding on for so long.\n\nWhen the light turns gold, come straight through. I will know it is you.",
                new(485.8f, 39.45f), new Vector2(450.6f, 25.55f), new Vector2(462.6f, 31.25f), new Vector2(474.6f, 37.05f))
        };

        public const string Reply =
            "Dear night post,\n\nYou knocked twice. I managed the latch all by myself. Nell is asleep in the chair and the lady who came with her has eaten six pears.\n\nKeep the jam pot.\n\nPip";
    }
}
