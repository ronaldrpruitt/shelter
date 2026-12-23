using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>One swap a rival is willing to make.</summary>
    public class TradeOffer
    {
        public ResourceKind Give, Get;
        public double GiveAmount, GetAmount;
    }

    /// <summary>What a diplomat brought home. One side can be zero: then it makes up for something.</summary>
    public sealed class Terms : TradeOffer
    {
        public int UntilSol;
    }
}
