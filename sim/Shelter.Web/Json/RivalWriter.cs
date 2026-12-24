using System;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

/// <summary>The other bases: how they feel about us and what we know about them.</summary>
internal static class RivalWriter
{
    // How much of a base our spies have to know before the screen may show it.
    private const int IntelForPeople = 1;
    private const int IntelForStrength = 2;
    private const int IntelForBuildings = MarsColony.IntelForTargets;

    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("rivals");
        foreach (Rival rival in colony.Rivals) WriteRival(json, colony, rival);
        json.WriteEndArray();
    }

    public static void WriteForecast(Utf8JsonWriter json, MissionForecast forecast, MissionKind kind, int teamSize)
    {
        json.WriteStartObject();
        json.WriteNumber("odds", forecast.Odds);
        json.WriteNumber("fuel", MarsColony.FuelFor(teamSize, kind));
        json.WriteNumber("most", MarsColony.LargestTeam(kind));
        json.WriteNumber("traced", forecast.Traced);
        json.WriteNumber("caught", forecast.Caught);
        if (forecast.Refusal != null) json.WriteString("why", Phrases.Sentence(forecast.Refusal));
        json.WriteEndObject();
    }

    private static void WriteLeader(Utf8JsonWriter json, Rival rival)
    {
        json.WriteStartObject("leader");
        json.WriteNumber("number", rival.Leader);
        json.WriteString("character", rival.Character.ToString());
        json.WriteEndObject();
    }

    private static void WriteRival(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteStartObject();
        json.WriteString("id", rival.Id);
        json.WriteString("name", rival.Name);
        json.WriteNumber("angle", rival.Angle);
        json.WriteNumber("distance", rival.Distance);
        json.WriteBoolean("beaten", rival.Beaten);
        WriteTreaty(json, colony, rival);
        WriteGoodwill(json, colony, rival);
        WriteLadder(json, colony, rival);
        WriteTalks(json, colony, rival);
        WriteOffers(json, colony, rival);
        WriteIntel(json, colony, rival);
        WriteMood(json, colony, rival);
        WriteLeader(json, rival);
        WriteWar(json, colony, rival);
        json.WriteEndObject();
    }

    private static void WriteTreaty(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteNumber("relation", Math.Round(rival.Relation));
        json.WriteString("treaty", rival.Treaty.ToString());
        json.WriteBoolean("grudge", rival.Grudge);
        if (rival.Treaty == Treaty.Peace) json.WriteNumber("peaceLeft", rival.TreatyEndSol - colony.Sol);
        if (rival.Treaty == Treaty.Allied) WriteAlliance(json, colony, rival);
    }

    private static void WriteAlliance(Utf8JsonWriter json, MarsColony colony, Rival ally)
    {
        json.WriteNumber("helpIn", Math.Max(0, ally.NextHelpSol - colony.Sol));
        json.WriteString("helpWith", Phrases.NameOf(colony.HelpWith));
        json.WriteString("noMen", Phrases.Sentence(colony.WhyNoHelp(ally, true)));
        json.WriteString("noGoods", Phrases.Sentence(colony.WhyNoHelp(ally, false)));
        json.WriteNumber("men", MarsColony.CanLend(ally));
        json.WriteNumber("owed", ally.Owed);
        if (ally.LentMen <= 0) return;
        json.WriteNumber("lent", ally.LentUntilSol - colony.Sol);
        json.WriteNumber("lentMen", ally.LentMen);
    }

    private static void WriteGoodwill(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteNumber("giftIn", Math.Max(0, rival.NextGiftSol - colony.Sol));
        json.WriteBoolean("bought", !rival.Stood && rival.Relation >= MarsColony.BoughtLimit - .5);
        if (MarsColony.CanBeBought(rival)) WriteSale(json, colony, rival);
        if (MarsColony.IsUpForBids(rival)) WriteBidding(json, colony, rival);
        if (colony.WantsToJoin(rival)) json.WriteNumber("plea", rival.PleaUntilSol - colony.Sol);
        if (colony.IsAsking(rival))
        {
            json.WriteStartObject("need");
            json.WriteString("what", Phrases.NameOf((ResourceKind)rival.NeedKind));
            json.WriteNumber("amount", rival.NeedAmount);
            json.WriteNumber("sols", rival.NeedUntilSol - colony.Sol);
            json.WriteEndObject();
        }
        LuxuryWriter.WriteCellar(json, colony, rival);
        json.WriteNumber("tradeIn", Math.Max(0, rival.NextTradeSol - colony.Sol));
        if (rival.DistressUntilSol > 0) WriteDistress(json, colony, rival);
    }

    /// <summary>Whether they would sell, and for how much once they have said so.</summary>
    private static void WriteSale(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteStartObject("sale");
        json.WriteString("why", Phrases.Sentence(colony.WhyNotAskToSell(rival)));
        json.WriteNumber("odds", colony.OddsOfSelling(rival));
        if (colony.HasPrice(rival))
        {
            json.WriteNumber("price", rival.AskingPrice);
            json.WriteNumber("sols", rival.PriceUntilSol - colony.Sol);
            json.WriteBoolean("last", rival.HasHaggled);
        }
        json.WriteEndObject();
    }

    private static void WriteDistress(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteNumber("distress", rival.DistressUntilSol - colony.Sol);
        json.WriteString("attacker", colony.AttackerOf(rival)?.Id);
        json.WriteNumber("besiegers", colony.BesiegersOf(rival));
        WriteBaseFromAbove(json, "siege", colony, rival);
    }

    /// <summary>What a drone over their base sees.</summary>
    public static void WriteBaseFromAbove(Utf8JsonWriter json, string key, MarsColony colony, Rival rival)
    {
        json.WriteStartArray(key);
        foreach (RivalBuilding building in colony.BaseSeenFromAbove(rival)) WriteBuilding(json, colony, rival, building);
        json.WriteEndArray();
    }

    /// <summary>Trade, peace, alliance: what comes next, and what is still missing for it.</summary>
    private static void WriteLadder(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteBoolean("trading", rival.Trading);
        json.WriteString("step", MarsColony.NextStep(rival).ToString());
        if (MarsColony.NextStep(rival) == LadderStep.Union) json.WriteNumber("stepCost", MarsColony.UnionCost(rival));
        json.WriteString("stepWhy", Phrases.Sentence(colony.WhyNotPropose(rival)));
    }

    private static void WriteBidding(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteStartObject("bidding");
        json.WriteNumber("sols", rival.BidsUntilSol - colony.Sol);
        json.WriteNumber("yours", rival.YourBid);
        json.WriteStartArray("sizes");
        foreach (double size in MarsColony.BidsFor(rival)) json.WriteNumberValue(size);
        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static void WriteTalks(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteString("fault", MarsColony.YouOweThem(rival) ? "you" : MarsColony.TheyOweYou(rival) ? "they" : "");
        json.WriteNumber("talks", colony.TalksMood(rival));
        json.WriteString("noTalks", Phrases.Sentence(colony.WhyNoDiplomat(rival)));
        json.WriteString("diplomat", colony.Diplomat?.Name);
        json.WriteString("diplomatId", colony.Diplomat?.Id);
        if (!colony.HasTerms(rival)) return;
        json.WriteStartObject("terms");
        json.WriteString("give", Phrases.NameOf(rival.Terms.Give));
        json.WriteNumber("giveAmount", rival.Terms.GiveAmount);
        json.WriteString("get", Phrases.NameOf(rival.Terms.Get));
        json.WriteNumber("getAmount", rival.Terms.GetAmount);
        json.WriteNumber("sols", rival.Terms.UntilSol - colony.Sol);
        json.WriteString("why", Phrases.Sentence(colony.WhyNotAccept(rival)));
        json.WriteEndObject();
    }

    private static void WriteOffers(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteStartArray("offers");
        foreach (TradeOffer offer in colony.OffersFrom(rival))
        {
            json.WriteStartObject();
            json.WriteString("give", Phrases.NameOf(offer.Give));
            json.WriteNumber("giveAmount", offer.GiveAmount);
            json.WriteString("get", Phrases.NameOf(offer.Get));
            json.WriteNumber("getAmount", offer.GetAmount);
            json.WriteString("why", colony.WhyNotTradeWith(rival, offer));
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private static void WriteIntel(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteNumber("alert", Math.Round(rival.Alert));
        json.WriteNumber("intel", rival.Intel);
        bool isWatching = colony.IsWatching(rival);
        int strength = colony.StrengthAsKnown(rival);
        if (isWatching || rival.Intel >= IntelForStrength) json.WriteNumber("strength", strength);
        if (rival.Intel >= IntelForPeople) json.WriteNumber("people", Rival.PeopleWith(strength));
        if (rival.Intel >= IntelForBuildings)
        {
            json.WriteStrings("buildings", RivalBase.BuildingsWith(strength));
            WriteBase(json, colony, rival);
        }
        if (!isWatching && rival.Intel > 0 && rival.SeenSol > 0) json.WriteNumber("seenAgo", colony.Sol - rival.SeenSol);
    }

    /// <summary>Where everything stands, for a picture of the place.</summary>
    private static void WriteBase(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteStartArray("base");
        foreach (RivalBuilding building in colony.BaseOf(rival)) WriteBuilding(json, colony, rival, building);
        json.WriteEndArray();
    }

    private static void WriteBuilding(Utf8JsonWriter json, MarsColony colony, Rival rival, RivalBuilding building)
    {
        json.WriteStartObject();
        json.WriteString("name", building.Name);
        json.WriteNumber("x", building.X);
        json.WriteNumber("y", building.Y);
        json.WriteNumber("watchers", building.Watchers);
        if (colony.IsDown(rival, building.Name)) json.WriteNumber("down", colony.RepairedIn(rival, building.Name));
        json.WriteEndObject();
    }

    private static void WriteMood(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteNumber("temper", MarsColony.TemperOf(rival));
        if (colony.Sol < rival.RevoltUntilSol) json.WriteNumber("revolt", rival.RevoltUntilSol - colony.Sol);
    }

    private static void WriteWar(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteNumber("stores", Math.Round(rival.Stores));
        json.WriteBoolean("war", rival.AtWar);
        if (!rival.AtWar) return;
        int solsToRaid = rival.NextRaidSol - colony.Sol;
        bool raidIsVisible = colony.IsWatching(rival) || solsToRaid <= colony.RaidWarning(rival);
        if (raidIsVisible) json.WriteNumber("raidIn", Math.Max(0, solsToRaid));
    }
}
