namespace Shelter.Logic.Content
{
    public enum LuxuryKind { Wine = 0, Brandy = 1, Whisky = 2, Spirits = 3, Tobacco = 4, Treats = 5, Keepsakes = 6, Guns = 7, Jewellery = 8 }

    /// <summary>One fine or meaningful thing. What it looks like and its story are up to the front end.</summary>
    public sealed class Luxury
    {
        public string Id, Name, Home;
        public LuxuryKind Kind;

        /// <summary>1 is good, 2 is rare, 3 is one of the last there is.</summary>
        public int Rarity;
    }
}
