using System.Collections.Generic;
using System.Linq;

namespace Shelter.Logic.Content
{
    /// <summary>Everything there is. Most colonies brought ten of their own from Earth.</summary>
    public static class LuxuryCatalog
    {
        /// <summary>Homes that are not colonies: found on trips, and made by your own people.</summary>
        public const string Mars = "mars", Workshop = "workshop";

        public static readonly IReadOnlyList<Luxury> All = new[]
        {
            Item("vostok", "saperavi", "Saperavi from a clay jar", LuxuryKind.Wine, 1),
            Item("vostok", "kindzmarauli", "Sweet red from Kakheti", LuxuryKind.Wine, 2),
            Item("vostok", "ararat10", "Armenian brandy, 10 years", LuxuryKind.Brandy, 1),
            Item("vostok", "ararat20", "Armenian brandy, 20 years", LuxuryKind.Brandy, 2),
            Item("vostok", "ararat40", "Armenian brandy, 40 years", LuxuryKind.Brandy, 3),
            Item("vostok", "ryevodka", "Winter rye vodka", LuxuryKind.Spirits, 1),
            Item("vostok", "horseradish", "Horseradish vodka", LuxuryKind.Spirits, 1),
            Item("vostok", "papirosy", "Black Sea tobacco", LuxuryKind.Tobacco, 1),
            Item("vostok", "osetra", "Osetra caviar", LuxuryKind.Treats, 3),
            Item("vostok", "zefir", "Chocolate bears", LuxuryKind.Treats, 1),

            Item("tianlong", "sauce5", "Sorghum baijiu", LuxuryKind.Spirits, 1),
            Item("tianlong", "sauce30", "Baijiu aged 30 years", LuxuryKind.Spirits, 3),
            Item("tianlong", "shaoxing", "Shaoxing rice wine, 20 years", LuxuryKind.Wine, 2),
            Item("tianlong", "osmanthus", "Osmanthus wine", LuxuryKind.Wine, 1),
            Item("tianlong", "ningxia", "Ningxia red", LuxuryKind.Wine, 2),
            Item("tianlong", "puerh", "Pu-erh tea, 1998", LuxuryKind.Treats, 2),
            Item("tianlong", "puerhold", "Pu-erh tea from ancient trees", LuxuryKind.Treats, 3),
            Item("tianlong", "bigred", "Rock tea from the cliffs", LuxuryKind.Treats, 3),
            Item("tianlong", "lotus", "Lotus moon cakes", LuxuryKind.Treats, 1),
            Item("tianlong", "yunnan", "Yunnan cigars", LuxuryKind.Tobacco, 1),

            Item("aurora", "aquavit", "Caraway aquavit", LuxuryKind.Spirits, 1),
            Item("aurora", "seaaquavit", "Aquavit that crossed the equator twice", LuxuryKind.Spirits, 2),
            Item("aurora", "aquavit25", "Aquavit aged 25 years", LuxuryKind.Spirits, 3),
            Item("aurora", "cloudberry", "Cloudberry liqueur", LuxuryKind.Spirits, 1),
            Item("aurora", "icecider", "Ice cider", LuxuryKind.Wine, 1),
            Item("aurora", "riesling", "Riesling from the Mosel, 1990", LuxuryKind.Wine, 2),
            Item("aurora", "beerenauslese", "Riesling of dried berries", LuxuryKind.Wine, 3),
            Item("aurora", "swedewhisky", "Nordic single malt", LuxuryKind.Whisky, 2),
            Item("aurora", "snus", "Snus in a birch box", LuxuryKind.Tobacco, 1),
            Item("aurora", "saltlic", "Salt liquorice", LuxuryKind.Treats, 1),

            Item("meridian", "malbec", "Malbec from the high Andes", LuxuryKind.Wine, 1),
            Item("meridian", "carmenere", "Carmenere, old vines", LuxuryKind.Wine, 2),
            Item("meridian", "anejo", "Tequila, 3 years in oak", LuxuryKind.Spirits, 1),
            Item("meridian", "extraanejo", "Tequila, 10 years in oak", LuxuryKind.Spirits, 3),
            Item("meridian", "mezcal", "Mezcal of wild agave", LuxuryKind.Spirits, 2),
            Item("meridian", "cachaca", "Cachaca in amburana wood", LuxuryKind.Spirits, 1),
            Item("meridian", "zacaparum", "Rum from above the clouds, 23 years", LuxuryKind.Spirits, 3),
            Item("meridian", "habano", "Hand-rolled cigars from the island", LuxuryKind.Tobacco, 3),
            Item("meridian", "robusto", "Short cigars from Esteli", LuxuryKind.Tobacco, 2),
            Item("meridian", "cacao", "Single-farm chocolate", LuxuryKind.Treats, 2),

            Item("baikal", "aszu5", "Tokaji, five baskets", LuxuryKind.Wine, 2),
            Item("baikal", "aszuess", "Tokaji essence", LuxuryKind.Wine, 3),
            Item("baikal", "bullsblood", "Bull's blood of Eger", LuxuryKind.Wine, 1),
            Item("baikal", "plumold", "Plum brandy, 12 years", LuxuryKind.Brandy, 2),
            Item("baikal", "apricotpal", "Apricot brandy", LuxuryKind.Brandy, 1),
            Item("baikal", "cedarnut", "Cedar nut spirit", LuxuryKind.Spirits, 1),
            Item("baikal", "bisongrass", "Bison grass vodka", LuxuryKind.Spirits, 1),
            Item("baikal", "mead", "Mead aged 15 years", LuxuryKind.Wine, 2),
            Item("baikal", "latakia", "Smoked pipe tobacco", LuxuryKind.Tobacco, 2),
            Item("baikal", "beluga", "Beluga caviar", LuxuryKind.Treats, 3),

            Item("solace", "bordeaux", "Left-bank Bordeaux, 2005", LuxuryKind.Wine, 2),
            Item("solace", "oldbordeaux", "Bordeaux, 1982", LuxuryKind.Wine, 3),
            Item("solace", "burgundy", "Red Burgundy, grand cru", LuxuryKind.Wine, 3),
            Item("solace", "sauternes", "Sauternes, 2001", LuxuryKind.Wine, 2),
            Item("solace", "champagne", "Vintage champagne", LuxuryKind.Wine, 1),
            Item("solace", "prestige", "Champagne from old vines", LuxuryKind.Wine, 3),
            Item("solace", "vsop", "Cognac VSOP", LuxuryKind.Brandy, 1),
            Item("solace", "xo25", "Cognac, 25 years", LuxuryKind.Brandy, 2),
            Item("solace", "horsdage", "Cognac, 60 years", LuxuryKind.Brandy, 3),
            Item("solace", "armagnac", "Armagnac, 1979", LuxuryKind.Brandy, 2),

            Item("kestrel", "speyside12", "Speyside scotch, 12 years", LuxuryKind.Whisky, 1),
            Item("kestrel", "sherry25", "Sherry cask scotch, 25 years", LuxuryKind.Whisky, 3),
            Item("kestrel", "islay16", "Islay scotch, 16 years", LuxuryKind.Whisky, 2),
            Item("kestrel", "islay30", "Islay scotch, 30 years", LuxuryKind.Whisky, 3),
            Item("kestrel", "campbeltown", "Campbeltown scotch, 21 years", LuxuryKind.Whisky, 2),
            Item("kestrel", "highland18", "Highland scotch, 18 years", LuxuryKind.Whisky, 2),
            Item("kestrel", "potstill", "Irish pot still whiskey", LuxuryKind.Whisky, 1),
            Item("kestrel", "sloegin", "Sloe gin", LuxuryKind.Spirits, 1),
            Item("kestrel", "flake", "Navy flake", LuxuryKind.Tobacco, 2),
            Item("kestrel", "shortbread", "Butter shortbread", LuxuryKind.Treats, 1),

            Item("halcyon", "daiginjo", "Sake, polished to a pearl", LuxuryKind.Wine, 2),
            Item("halcyon", "koshu", "Aged sake, 15 years", LuxuryKind.Wine, 3),
            Item("halcyon", "junmai", "Mountain sake", LuxuryKind.Wine, 1),
            Item("halcyon", "umeshu", "Plum wine", LuxuryKind.Wine, 1),
            Item("halcyon", "mizunara18", "Japanese whisky, 18 years", LuxuryKind.Whisky, 2),
            Item("halcyon", "mizunara35", "Japanese whisky, 35 years", LuxuryKind.Whisky, 3),
            Item("halcyon", "imo", "Sweet potato shochu", LuxuryKind.Spirits, 1),
            Item("halcyon", "awamori", "Island awamori, 25 years", LuxuryKind.Spirits, 2),
            Item("halcyon", "gyokuro", "Shade-grown green tea", LuxuryKind.Treats, 2),
            Item("halcyon", "kizami", "Fine-cut pipe tobacco", LuxuryKind.Tobacco, 1),

            Item("ironwood", "highrye", "Kentucky bourbon, high rye", LuxuryKind.Whisky, 1),
            Item("ironwood", "wheated12", "Wheated bourbon, 12 years", LuxuryKind.Whisky, 2),
            Item("ironwood", "wheated23", "Bourbon, 23 years", LuxuryKind.Whisky, 3),
            Item("ironwood", "bonded", "Bottled-in-bond rye", LuxuryKind.Whisky, 1),
            Item("ironwood", "tennessee", "Tennessee whiskey, single barrel", LuxuryKind.Whisky, 2),
            Item("ironwood", "applejack", "Applejack, 15 years", LuxuryKind.Brandy, 2),
            Item("ironwood", "napacab", "Napa cabernet", LuxuryKind.Wine, 2),
            Item("ironwood", "icewine", "Canadian ice wine", LuxuryKind.Wine, 2),
            Item("ironwood", "perique", "Perique from Louisiana", LuxuryKind.Tobacco, 3),
            Item("ironwood", "maple", "Dark maple syrup", LuxuryKind.Treats, 1),

            Item("cassini", "barolo", "Barolo, 2010", LuxuryKind.Wine, 2),
            Item("cassini", "brunello", "Brunello, 1997", LuxuryKind.Wine, 3),
            Item("cassini", "prosecco", "Prosecco", LuxuryKind.Wine, 1),
            Item("cassini", "vinsanto", "Vin santo, 10 years", LuxuryKind.Wine, 2),
            Item("cassini", "vintageport", "Vintage port, 1977", LuxuryKind.Wine, 3),
            Item("cassini", "tawny20", "Tawny port, 20 years", LuxuryKind.Wine, 1),
            Item("cassini", "madeira", "Madeira, 1920", LuxuryKind.Wine, 3),
            Item("cassini", "jerez", "Brandy from Jerez", LuxuryKind.Brandy, 2),
            Item("cassini", "grappa", "Barolo grappa", LuxuryKind.Spirits, 1),
            Item("cassini", "toscano", "Tuscan cigars", LuxuryKind.Tobacco, 2),

            Item("mars", "fireopal", "Martian fire opal", LuxuryKind.Keepsakes, 2),
            Item("mars", "olivine", "Green crystal from a volcano", LuxuryKind.Keepsakes, 2),
            Item("mars", "blueberries", "Martian blueberries", LuxuryKind.Keepsakes, 1),
            Item("mars", "impactglass", "Glass from a crater", LuxuryKind.Keepsakes, 1),
            Item("mars", "meteorite", "Slice of an iron meteorite", LuxuryKind.Keepsakes, 2),
            Item("mars", "ripples", "Stone from an old lake", LuxuryKind.Keepsakes, 1),
            Item("mars", "firstflag", "Flag from the first landing", LuxuryKind.Keepsakes, 3),
            Item("mars", "oldwheel", "Wheel of an old rover", LuxuryKind.Keepsakes, 3),

            Item("workshop", "peacepipe", "Peace pipe", LuxuryKind.Keepsakes, 2),
            Item("workshop", "marsvase", "Vase of Martian glass", LuxuryKind.Keepsakes, 1),
            Item("workshop", "basemodel", "Model of your base", LuxuryKind.Keepsakes, 1),
            Item("workshop", "goldrifle", "Gold-plated rifle", LuxuryKind.Keepsakes, 2),
            Item("workshop", "goldrobot", "Gold-plated robot", LuxuryKind.Keepsakes, 3),

            Item("harmattan", "mintteagold", "Gunpowder tea with mint", LuxuryKind.Treats, 1),
            Item("harmattan", "yirgacheffe", "Wild forest coffee", LuxuryKind.Treats, 2),
            Item("harmattan", "boukha", "Fig spirit from Tunis", LuxuryKind.Spirits, 1),
            Item("harmattan", "constantia", "Sweet wine of Constantia", LuxuryKind.Wine, 3),
            Item("harmattan", "pinotage", "Pinotage, old bush vines", LuxuryKind.Wine, 1),
            Item("harmattan", "capebrandy", "Cape brandy, 20 years", LuxuryKind.Brandy, 2),
            Item("olympia", "retsina", "Retsina from the barrel", LuxuryKind.Wine, 1),
            Item("olympia", "santorini", "White wine from a volcano", LuxuryKind.Wine, 2),
            Item("olympia", "commandaria", "Commandaria, 30 years", LuxuryKind.Wine, 3),
            Item("olympia", "ouzo", "Ouzo from Lesbos", LuxuryKind.Spirits, 1),
            Item("olympia", "mastiha", "Mastic liqueur", LuxuryKind.Spirits, 2),
            Item("olympia", "metaxa", "Greek brandy, 40 years", LuxuryKind.Brandy, 3),
            Item("lakshmi", "darjeeling", "First flush Darjeeling", LuxuryKind.Treats, 2),
            Item("lakshmi", "kesar", "Saffron sweets", LuxuryKind.Treats, 1),
            Item("lakshmi", "amrut", "Indian single malt", LuxuryKind.Whisky, 2),
            Item("lakshmi", "oldmonk", "Dark rum, 18 years", LuxuryKind.Spirits, 1),
            Item("lakshmi", "feni", "Cashew feni", LuxuryKind.Spirits, 2),
            Item("lakshmi", "sandal", "Sandalwood tobacco", LuxuryKind.Tobacco, 2),
            Item("pacifica", "kona", "Coffee from a volcano slope", LuxuryKind.Treats, 2),
            Item("pacifica", "manuka", "Manuka honey", LuxuryKind.Treats, 1),
            Item("pacifica", "shiraz", "Barossa shiraz, 1998", LuxuryKind.Wine, 3),
            Item("pacifica", "sauvignon", "Sauvignon from Marlborough", LuxuryKind.Wine, 1),
            Item("pacifica", "tasmalt", "Tasmanian single malt", LuxuryKind.Whisky, 3),
            Item("pacifica", "overproof", "Overproof navy rum", LuxuryKind.Spirits, 2),
        };

        private static readonly Dictionary<string, Luxury> ById =
            All.Concat(TreasureCatalog.Guns).Concat(TreasureCatalog.Jewellery).ToDictionary(luxury => luxury.Id);

        /// <summary>Guns and jewellery too.</summary>
        public static IEnumerable<Luxury> Everything { get { return ById.Values; } }

        /// <summary>Null for something that is no longer in the game.</summary>
        public static Luxury Find(string id) { return id != null && ById.TryGetValue(id, out Luxury found) ? found : null; }

        public static IEnumerable<Luxury> From(string colonyId) { return Everything.Where(luxury => luxury.Home == colonyId); }

        private static Luxury Item(string home, string id, string name, LuxuryKind kind, int rarity)
        {
            return new Luxury { Home = home, Id = id, Name = name, Kind = kind, Rarity = rarity };
        }
    }
}
