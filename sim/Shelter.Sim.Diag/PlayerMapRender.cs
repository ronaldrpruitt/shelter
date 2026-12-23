using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Presentation;

namespace Shelter.Sim.Diag
{
    /// <summary>
    /// Draws what the PLAYER sees, straight from <see cref="MapPresenter"/> — not from the
    /// map model.
    ///
    /// This is the difference that matters: <see cref="MapRender"/> is an omniscient audit
    /// of the generator, while this is the actual screen, fog of war and all. Rendering the
    /// presenter rather than the model is what proves the presenter is the single source of
    /// truth for the map view, and it catches fog-of-war leaks the moment they appear.
    /// </summary>
    public static class PlayerMapRender
    {
        private const int Width = 71;
        private const int Height = 31;

        public static void Draw(List<MapMarker> markers, MapRings rings)
        {
            char[,] grid = new char[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    grid[y, x] = ' ';

            // --- Reach circles, drawn first so markers sit on top. The two are different
            //     numbers and the player must be able to see both. ---
            Circle(grid, rings.VehicleRangeRadius, '.');
            if (rings.NetworkReachRadius > rings.VehicleRangeRadius + 1e-9)
                Circle(grid, rings.NetworkReachRadius, ',');

            foreach (MapMarker m in markers)
            {
                int x = (int)Math.Round(Width / 2 + m.X * (Width / 2 - 1));
                int y = (int)Math.Round(Height / 2 - m.Y * (Height / 2 - 1));
                if (x < 0 || x >= Width || y < 0 || y >= Height) continue;
                grid[y, x] = Glyph(m);
            }

            grid[Height / 2, Width / 2] = '@';

            Console.WriteLine("  +" + new string('-', Width) + "+");
            for (int y = 0; y < Height; y++)
            {
                char[] row = new char[Width];
                for (int x = 0; x < Width; x++) row[x] = grid[y, x];
                Console.WriteLine("  |" + new string(row) + "|");
            }
            Console.WriteLine("  +" + new string('-', Width) + "+");
            Console.WriteLine("  @ colony   ? unsurveyed contact   * ice   o ore   R rare   w wreck");
            Console.WriteLine("  ^ high ground   c cache   d supply drop   X rival   lowercase = unreachable");
            Console.WriteLine("  . vehicle range   , network reach (depots extend it)");
        }

        /// <summary>
        /// Uppercase is reachable, lowercase is not. One glyph carrying both identity and
        /// reachability, because on a map a site you cannot get to has to look different at
        /// a glance — a flight-only site one ring out otherwise reads as nearer than a
        /// drivable site three rings out.
        /// </summary>
        private static char Glyph(MapMarker m)
        {
            if (m.State == MapMarkerState.RivalClaimed) return 'X';

            char c;
            switch (m.Kind)
            {
                case MapMarkerKind.Ice:        c = '*'; break;
                case MapMarkerKind.Ore:        c = 'o'; break;
                case MapMarkerKind.RareMetals: c = 'R'; break;
                case MapMarkerKind.Wreck:      c = 'w'; break;
                case MapMarkerKind.LavaTube:   c = 'n'; break;
                case MapMarkerKind.Anomaly:    c = 'A'; break;
                case MapMarkerKind.Signal:     c = '!'; break;
                case MapMarkerKind.SupplyDrop: c = 'd'; break;
                case MapMarkerKind.Cache:      c = 'c'; break;
                case MapMarkerKind.HighGround: c = '^'; break;
                default:                       c = '?'; break;
            }
            return m.Reachable ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);
        }

        private static void Circle(char[,] grid, double radius, char ink)
        {
            if (radius <= 0.0) return;
            for (int deg = 0; deg < 360; deg += 2)
            {
                double a = deg * Math.PI / 180.0;
                int x = (int)Math.Round(Width / 2 + Math.Cos(a) * radius * (Width / 2 - 1));
                int y = (int)Math.Round(Height / 2 - Math.Sin(a) * radius * (Height / 2 - 1));
                if (x < 0 || x >= Width || y < 0 || y >= Height) continue;
                if (grid[y, x] == ' ') grid[y, x] = ink;
            }
        }

        /// <summary>The detail panel, for the markers the player could actually act on.</summary>
        public static void ListReachable(List<MapMarker> markers)
        {
            Console.WriteLine();
            Console.WriteLine("  REACHABLE NOW");
            foreach (MapMarker m in markers.Where(m => m.Reachable).OrderBy(m => m.Ring))
                Console.WriteLine("    ring " + m.Ring + "  " + m.Label.PadRight(26)
                    + m.Terrain.PadRight(16)
                    + (m.KnownYield > 0 ? "yield " + m.KnownYield.ToString("F2") : "unsurveyed"));

            Console.WriteLine();
            Console.WriteLine("  KNOWN BUT OUT OF REACH");
            foreach (IGrouping<string, MapMarker> g in markers.Where(m => !m.Reachable)
                         .GroupBy(m => m.Unreachable ?? "unknown"))
                Console.WriteLine("    " + g.Count().ToString().PadLeft(3) + "  " + g.Key);
        }
    }
}
