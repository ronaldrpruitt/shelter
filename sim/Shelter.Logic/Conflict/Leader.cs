namespace Shelter.Logic.Conflict
{
    /// <summary>What a leader is like. Drawn at random, so the same colony is somebody else next game.</summary>
    public enum Character
    {
        Vain = 0,
        Proud = 1,
        Honest = 2,
        Nervous = 3,
        Shrewd = 4,
        Admirer = 5,
    }

    /// <summary>How you speak to them.</summary>
    public enum Approach
    {
        Kind = 0,
        Plain = 1,
        Threat = 2,
    }

    /// <summary>What the conversation is about. The most pressing thing comes first.</summary>
    public enum Subject
    {
        War = 0,
        TheyRobbedYou = 1,
        YouWrongedThem = 2,
        TheyThreaten = 3,
        Nothing = 4,
        /// <summary>You helped them more than once and got nothing back.</summary>
        TheyOweAFavour = 5,
    }

    /// <summary>How they took it.</summary>
    public enum Reaction
    {
        PaysAll = 0,
        PaysSome = 1,
        Denies = 2,
        Offended = 3,
        Pleased = 4,
        WillListen = 5,
        BacksDown = 6,
        Unmoved = 7,
        GoesToWar = 8,
    }

    /// <summary>Their answer, and the materials that came with it.</summary>
    public sealed class Reply
    {
        public string Refusal;
        public Reaction Reaction;
        public double Materials;
    }
}
