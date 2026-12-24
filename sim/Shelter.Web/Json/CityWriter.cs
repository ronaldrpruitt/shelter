using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

/// <summary>The city: before it is founded what it would take, and after that everything there is to do in it.</summary>
internal static class CityWriter
{
    private static readonly double[] Shares = { .25, .5, .75 };

    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteNumber("credits", Math.Floor(colony.Credits));
        json.WriteStartObject("city");
        json.WriteBoolean("founded", colony.City != null);
        if (colony.City == null) WritePlan(json, colony);
        else WriteCity(json, colony, colony.City);
        json.WriteEndObject();
        WriteClunkers(json, colony);
    }

    // ------------------------------------------------------------ before it is there ---

    private static void WritePlan(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteString("whyNot", Phrases.Sentence(colony.WhyNoCity()));
        json.WriteNumber("friends", colony.CityFriends.Count());
        json.WriteNumber("needed", MarsColony.PartnersNeeded);
        json.WriteNumber("fromSol", MarsColony.FirstCitySol);
        json.WriteStartArray("shares");
        foreach (double share in Shares)
        {
            json.WriteStartObject();
            json.WriteNumber("share", share);
            json.WriteNumber("materials", MarsColony.CityMaterials * share);
            json.WriteNumber("stone", MarsColony.CityStone * share);
            WritePartners(json, colony, colony.PartnersFor(share));
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private static void WritePartners(Utf8JsonWriter json, MarsColony colony, System.Collections.Generic.IEnumerable<CityPartner> partners)
    {
        json.WriteStartArray("partners");
        foreach (CityPartner partner in partners)
        {
            json.WriteStartObject();
            json.WriteString("id", partner.RivalId);
            json.WriteString("name", colony.RivalById(partner.RivalId)?.Name ?? partner.RivalId);
            json.WriteNumber("share", Math.Round(partner.Share, 3));
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    // ------------------------------------------------------------ the city itself ---

    private static void WriteCity(Utf8JsonWriter json, MarsColony colony, City city)
    {
        json.WriteString("id", City.Id);
        json.WriteString("name", city.Name);
        json.WriteNumber("angle", city.Angle);
        json.WriteNumber("distance", city.Distance);
        json.WriteNumber("share", Math.Round(city.Share, 3));
        WritePartners(json, colony, city.Partners);
        json.WriteBoolean("open", colony.IsCityOpen);
        json.WriteNumber("opensIn", Math.Max(0, city.OpenSol - colony.Sol));
        json.WriteNumber("foundingSols", Math.Max(1, city.OpenSol - city.FoundedSol));
        json.WriteNumber("people", Math.Round(city.People));
        json.WriteNumber("shape", Math.Round(city.Shape, 2));
        json.WriteBoolean("runDown", city.IsRunDown);
        json.WriteNumber("income", colony.CityIncome);
        json.WriteNumber("upkeepMaterials", Math.Round(colony.CityUpkeepMaterials, 1));
        json.WriteNumber("upkeepPower", Math.Round(colony.CityUpkeepPower, 1));
        json.WriteStrings("places", city.Places);
        WriteWork(json, colony, city);
        WriteMarket(json, colony, city);
        WriteBar(json, colony, city);
    }

    private static void WriteWork(Utf8JsonWriter json, MarsColony colony, City city)
    {
        if (city.Work != null)
        {
            json.WriteStartObject("work");
            json.WriteString("name", city.Work);
            json.WriteNumber("left", Math.Max(1, city.WorkDueSol - colony.Sol));
            json.WriteNumber("sols", Math.Max(1, city.WorkDueSol - city.WorkStartSol));
            json.WriteEndObject();
        }
        json.WriteStartArray("offers");
        foreach (CityPlace place in colony.CityOffers)
        {
            json.WriteStartObject();
            json.WriteString("name", place.Name);
            json.WriteNumber("cost", colony.YourCityCost(place));
            json.WriteNumber("sols", place.Sols);
            json.WriteString("whyNot", Phrases.Sentence(colony.WhyNotBuildInCity(place)));
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private static void WriteMarket(Utf8JsonWriter json, MarsColony colony, City city)
    {
        json.WriteStartArray("wares");
        foreach (CityWare ware in city.Wares) LuxuryWriter.WriteItem(json, ware.Item, ware.Price);
        json.WriteEndArray();
        json.WriteNumber("newWaresIn", Math.Max(0, city.NextWaresSol - colony.Sol));
        json.WriteNumber("load", MarsColony.CityLoad);
        json.WriteStartArray("loads");
        foreach (ResourceKind kind in MarsColony.SellableInCity)
        {
            json.WriteStartObject();
            json.WriteString("name", Phrases.NameOf(kind));
            json.WriteNumber("kind", (int)kind);
            json.WriteNumber("pays", colony.CityPaysForLoad(kind));
            json.WriteBoolean("enough", colony.Resources.Has(kind, MarsColony.CityLoad));
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteStartObject("pays");
        foreach (string item in colony.Luxuries.Distinct()) json.WriteNumber(item, colony.CityPays(item));
        json.WriteEndObject();
        json.WriteStartArray("yard");
        foreach (Clunker clunker in city.Yard) WriteClunker(json, colony, clunker, colony.WhyNotBuyClunker(clunker));
        json.WriteEndArray();
        json.WriteNumber("newYardIn", Math.Max(0, city.NextYardSol - colony.Sol));
    }

    private static void WriteBar(Utf8JsonWriter json, MarsColony colony, City city)
    {
        if (city.Recruit is { } recruit)
        {
            json.WriteStartObject("recruit");
            json.WriteString("name", recruit.Name);
            json.WriteNumber("field", recruit.Field);
            json.WriteNumber("level", recruit.Level);
            json.WriteNumber("price", recruit.Price);
            json.WriteEndObject();
        }
        json.WriteString("noHire", Phrases.Sentence(colony.WhyNotHire()));
        json.WriteNumber("rumourPrice", MarsColony.RumourPrice);
        json.WriteString("noRumour", Phrases.Sentence(colony.WhyNoRumour()));
        json.WriteString("heard", city.Heard);
    }

    // ------------------------------------------------------------ old robots ---

    private static void WriteClunkers(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteBoolean("judgesClunkers", colony.CanJudgeClunkers);
        json.WriteBoolean("halfKit", colony.HasHalfKit);
        json.WriteNumber("fixClunkerCost", MarsColony.FixClunkerCost);
        json.WriteStartArray("clunkers");
        foreach (Clunker clunker in colony.Clunkers) WriteClunker(json, colony, clunker, colony.WhyNotFix(clunker));
        json.WriteEndArray();
    }

    /// <summary>How good it is only shows when somebody at home knows about machines.</summary>
    private static void WriteClunker(Utf8JsonWriter json, MarsColony colony, Clunker clunker, string whyNot)
    {
        json.WriteStartObject();
        json.WriteString("id", clunker.Id);
        json.WriteString("name", clunker.Name);
        json.WriteNumber("job", (int)clunker.Job);
        json.WriteNumber("past", clunker.Past);
        json.WriteNumber("price", clunker.Price);
        if (colony.CanJudgeClunkers) json.WriteNumber("quality", clunker.Quality);
        json.WriteBoolean("fixed", clunker.IsDependable);
        json.WriteBoolean("works", colony.IsWorking(clunker));
        json.WriteNumber("backIn", Math.Max(0, clunker.BrokenUntilSol - colony.Sol));
        json.WriteString("whyNot", Phrases.Sentence(whyNot));
        json.WriteEndObject();
    }

    // ------------------------------------------------------------ the card table ---

    /// <summary>What everybody at the table can see. The dealer's second card stays out of it while it lies face down.</summary>
    public static void WriteTable(Utf8JsonWriter json, MarsColony colony)
    {
        Blackjack table = colony.Table;
        json.WriteStartObject();
        json.WriteNumber("credits", Math.Floor(colony.Credits));
        json.WriteNumber("left", colony.LeftToStake);
        json.WriteNumbers("bets", MarsColony.Bets);
        json.WriteBoolean("seated", table != null);
        if (table != null) WriteRound(json, colony, table);
        json.WriteEndObject();
    }

    private static void WriteRound(Utf8JsonWriter json, MarsColony colony, Blackjack table)
    {
        json.WriteString("phase", table.Phase.ToString());
        json.WriteNumber("round", table.Rounds);
        json.WriteNumber("current", table.Current);
        json.WriteNumber("paid", table.Paid);
        json.WriteNumber("staked", table.Staked);
        json.WriteNumber("insurance", table.Insurance);
        json.WriteBoolean("shuffled", table.WasShuffled);
        json.WriteBoolean("watched", table.IsWatched);
        json.WriteBoolean("canDouble", table.CanDouble);
        json.WriteBoolean("canSplit", table.CanSplit);
        json.WriteBoolean("hidden", table.IsHidden);
        json.WriteString("heard", colony.City?.Heard);
        json.WriteStartArray("hands");
        foreach (CardHand hand in table.Hands) WriteHand(json, hand, false);
        json.WriteEndArray();
        json.WritePropertyName("dealer");
        WriteHand(json, table.Dealer, table.IsHidden);
        json.WriteStartArray("guests");
        foreach (TableGuest guest in table.Guests)
        {
            json.WriteStartObject();
            json.WriteString("name", guest.Name);
            json.WriteString("kind", guest.Kind);
            json.WriteString("id", guest.Id);
            json.WritePropertyName("hand");
            WriteHand(json, guest.Hand, false);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private static void WriteHand(Utf8JsonWriter json, CardHand hand, bool isHidden)
    {
        json.WriteStartObject();
        json.WriteNumbers("cards", isHidden ? hand.Cards.Take(1) : hand.Cards);
        json.WriteNumber("total", isHidden && hand.Cards.Count > 0 ? CardHand.ValueOf(hand.Cards[0]) : hand.Total);
        json.WriteBoolean("soft", !isHidden && hand.IsSoft);
        json.WriteNumber("bet", hand.Bet);
        json.WriteString("result", hand.Result.ToString());
        json.WriteEndObject();
    }
}
