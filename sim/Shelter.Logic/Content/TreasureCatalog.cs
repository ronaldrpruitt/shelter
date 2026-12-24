using System.Collections.Generic;

namespace Shelter.Logic.Content
{
    /// <summary>Guns to collect, of which there is only one each, and jewellery (asked for, 2026-12-23).</summary>
    public static class TreasureCatalog
    {
        /// <summary>Where they turn up, when it is not with a colony.</summary>
        public const string Outlaws = "outlaws", Wrecks = "wrecks", Legends = "legends";

        internal static readonly IReadOnlyList<Luxury> Guns = new[]
        {
            Item("outlaws", "duster", "Duster", LuxuryKind.Guns, 1),
            Item("outlaws", "tinsnap", "Tin Snap", LuxuryKind.Guns, 1),
            Item("outlaws", "lamplighter", "Lamplighter", LuxuryKind.Guns, 1),
            Item("wrecks", "stationmaster", "Station Master", LuxuryKind.Guns, 1),
            Item("kestrel", "kestrelsnub", "Harrier", LuxuryKind.Guns, 2),
            Item("outlaws", "quietword", "Quiet Word", LuxuryKind.Guns, 2),
            Item("outlaws", "magpiepair", "Left Hand", LuxuryKind.Guns, 2),
            Item("outlaws", "drumroll", "Drum Roll", LuxuryKind.Guns, 2),
            Item("solace", "solacecarved", "Garden Gate", LuxuryKind.Guns, 2),
            Item("wrecks", "nightporter", "Night Porter", LuxuryKind.Guns, 2),
            Item("cassini", "cassinigilt", "Cardinal", LuxuryKind.Guns, 3),
            Item("outlaws", "lastorders", "Last Orders", LuxuryKind.Guns, 3),
            Item("outlaws", "pipefitter", "Pipefitter", LuxuryKind.Guns, 1),
            Item("outlaws", "dustrunner", "Dust Runner", LuxuryKind.Guns, 1),
            Item("outlaws", "workhorse", "Workhorse", LuxuryKind.Guns, 1),
            Item("wrecks", "surveyor", "Surveyor", LuxuryKind.Guns, 1),
            Item("ironwood", "ironwoodtrail", "Trail Boss", LuxuryKind.Guns, 2),
            Item("vostok", "borderguard", "Border Guard", LuxuryKind.Guns, 2),
            Item("tianlong", "longmarch", "Long March", LuxuryKind.Guns, 2),
            Item("outlaws", "twinvoice", "Twin Voice", LuxuryKind.Guns, 2),
            Item("outlaws", "sandpiper", "Sandpiper", LuxuryKind.Guns, 2),
            Item("halcyon", "halcyonblue", "Blue Hour", LuxuryKind.Guns, 3),
            Item("outlaws", "ghostwriter", "Ghostwriter", LuxuryKind.Guns, 3),
            Item("outlaws", "kingmaker", "Kingmaker", LuxuryKind.Guns, 3),
            Item("outlaws", "farsight", "Farsight", LuxuryKind.Guns, 1),
            Item("wrecks", "wolfwatch", "Wolf Watch", LuxuryKind.Guns, 1),
            Item("baikal", "baikalfrost", "Hard Frost", LuxuryKind.Guns, 2),
            Item("aurora", "auroraglass", "Northern Light", LuxuryKind.Guns, 2),
            Item("outlaws", "oldpatience", "Old Patience", LuxuryKind.Guns, 2),
            Item("outlaws", "horizonline", "Horizon Line", LuxuryKind.Guns, 3),
            Item("meridian", "sundial", "Sundial", LuxuryKind.Guns, 3),
            Item("outlaws", "widowsveil", "Black Veil", LuxuryKind.Guns, 3),
            Item("outlaws", "doorknocker", "Door Knocker", LuxuryKind.Guns, 1),
            Item("outlaws", "rabble", "Rabble", LuxuryKind.Guns, 1),
            Item("wrecks", "airlock", "Airlock", LuxuryKind.Guns, 1),
            Item("outlaws", "thunderbox", "Thunderbox", LuxuryKind.Guns, 2),
            Item("outlaws", "twobarons", "Two Barons", LuxuryKind.Guns, 2),
            Item("outlaws", "grandmother", "Grandmother", LuxuryKind.Guns, 3),
            Item("outlaws", "gravelking", "Gravel King", LuxuryKind.Guns, 3),
            Item("outlaws", "glowworm", "Glowworm", LuxuryKind.Guns, 1),
            Item("outlaws", "staticarc", "Static", LuxuryKind.Guns, 2),
            Item("outlaws", "sunflower", "Sunflower", LuxuryKind.Guns, 2),
            Item("outlaws", "bluebell", "Bluebell", LuxuryKind.Guns, 2),
            Item("outlaws", "emberheart", "Emberheart", LuxuryKind.Guns, 3),
            Item("outlaws", "coldstar", "Cold Star", LuxuryKind.Guns, 3),
            Item("legends", "marrowsdebt", "Marrow's Debt", LuxuryKind.Guns, 3),
            Item("legends", "whisper", "The Whisper", LuxuryKind.Guns, 3),
            Item("legends", "coyotemoon", "Coyote Moon", LuxuryKind.Guns, 3),
            Item("legends", "twotanks", "Two Tanks", LuxuryKind.Guns, 3),
            Item("legends", "redplanet", "The Red Planet", LuxuryKind.Guns, 3),
        };

        internal static readonly IReadOnlyList<Luxury> Jewellery = new[]
        {
            Item(Outlaws, "goldring", "Gold ring", LuxuryKind.Jewellery, 1),
            Item(Outlaws, "goldchain", "Heavy gold chain", LuxuryKind.Jewellery, 1),
            Item(Outlaws, "cufflinks", "Gold cufflinks", LuxuryKind.Jewellery, 1),
            Item(Outlaws, "goldwatch", "Gold pocket watch", LuxuryKind.Jewellery, 2),
            Item(Outlaws, "emeraldring", "Emerald ring", LuxuryKind.Jewellery, 2),
            Item(Outlaws, "rubypendant", "Ruby pendant", LuxuryKind.Jewellery, 2),
            Item(Outlaws, "goldbars", "Bank gold", LuxuryKind.Jewellery, 3),
            Item(Outlaws, "goldcrown", "Gold tiara", LuxuryKind.Jewellery, 3),
        };

        private static Luxury Item(string home, string id, string name, LuxuryKind kind, int rarity)
        {
            return new Luxury { Home = home, Id = id, Name = name, Kind = kind, Rarity = rarity };
        }
    }
}
