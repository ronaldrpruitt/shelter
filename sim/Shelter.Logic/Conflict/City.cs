using System.Collections.Generic;

namespace Shelter.Logic.Conflict
{
    /// <summary>A colony that pays for the city together with you.</summary>
    public sealed class CityPartner
    {
        public string RivalId;
        public double Share;
    }

    /// <summary>Something on a stall at the market.</summary>
    public sealed class CityWare
    {
        public string Item;
        public double Price;
    }

    /// <summary>Somebody in the bar who is looking for work.</summary>
    public sealed class CityRecruit
    {
        public string Name;
        public int Field, Level;
        public double Price;
    }

    /// <summary>
    /// A town several colonies own together, with money of its own. Plain data, so that it can be saved as it is.
    /// The rules are in MarsColony.City.cs. The plan is in docs/cities.md.
    /// </summary>
    public sealed class City
    {
        public const string Id = "city";

        public string Name;

        /// <summary>Where it stands: a direction from your base in radians, and how far, where the edge of the map is 1.</summary>
        public double Angle, Distance;

        /// <summary>It stands halfway between you and the others, not next door to you.</summary>
        public bool IsHalfway;

        /// <summary>Your part of what it costs and what it earns, from 0 to 1.</summary>
        public double Share;
        public List<CityPartner> Partners = new List<CityPartner>();

        public int FoundedSol, OpenSol;

        /// <summary>What stands there. See CityPlace.</summary>
        public List<string> Places = new List<string>();
        public string Work;
        public int WorkStartSol, WorkDueSol;

        public double People;

        /// <summary>From 0 to 1. It falls when your part of the upkeep is not paid, and the lights go out.</summary>
        public double Shape = 1.0;
        public bool IsRunDown;

        // the market
        public List<CityWare> Wares = new List<CityWare>();
        public int NextWaresSol;

        /// <summary>How much you sold there lately. Everybody pays a little less for one more.</summary>
        public double Glut, GoodsGlut;

        // the clunker yard
        public List<Clunker> Yard = new List<Clunker>();
        public int NextYardSol;

        // the bar
        public CityRecruit Recruit;
        public int NextRecruitSol, NextRumourSol;

        /// <summary>The last thing you were told in the bar.</summary>
        public string Heard;

        /// <summary>What you put on the card table this sol, and which sol that was.</summary>
        public double Staked;
        public int StakedSol;

        /// <summary>Credits it earned you last sol.</summary>
        public double Earned;
    }

    /// <summary>One thing that can be put up in a city.</summary>
    public sealed class CityPlace
    {
        public const string Market = "Market", Bar = "Bar", Rail = "Rail";

        public string Name;
        public int Materials, Sols;

        /// <summary>Credits a sol for all owners together, when the city is full and in good shape.</summary>
        public double Earns;

        public static readonly IReadOnlyList<CityPlace> All = new[]
        {
            new CityPlace { Name = Market, Materials = 200, Sols = 10, Earns = 9.0 },
            new CityPlace { Name = Bar, Materials = 120, Sols = 8, Earns = 8.0 },
            new CityPlace { Name = Rail, Materials = 150, Sols = 15, Earns = 6.0 }, // and more for every stretch of track
        };
    }

    public enum ClunkerJob { Sweeper = 0, Hauler = 1, Picker = 2, Welder = 3, Lookout = 4 }

    /// <summary>An old robot, patched up and sold cheap. It does one job and breaks down often.</summary>
    public sealed class Clunker
    {
        public string Id, Name;
        public ClunkerJob Job;

        /// <summary>Which of the stories it tells about itself.</summary>
        public int Past;

        /// <summary>1 junk, 2 fair, 3 sound, 4 something special under the rust.</summary>
        public int Quality;
        public bool IsDependable;

        /// <summary>It stands still until then. Zero when it works.</summary>
        public int BrokenUntilSol;
        public double Price;
    }
}
