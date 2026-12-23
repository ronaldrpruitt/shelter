using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;

namespace Shelter.Sim.Diag
{
    /// <summary>
    /// Draws a generated map as text so a human can LOOK at it.
    ///
    /// This exists because of a discipline the art work taught us the hard way: write,
    /// render, LOOK, fix. A map generator that "looks right in the source" can produce
    /// everything bunched in one quadrant, four ice fields on top of each other, or a
    /// canyon site a rover can never reach, and none of that is visible from reading
    /// MapGenerator. It is immediately visible here.
    ///
    /// It is also the fastest answer to "is each landing site genuinely a different
    /// place" — the terrain mix and where the ice sits are supposed to differ per site,
    /// and side-by-side pictures settle that in seconds.
    /// </summary>
    public static class MapRender
    {
        private const int Width = 71;     // odd, so the colony sits on an exact centre column
        private const int Height = 31;

        /// <summary>Glyph per site kind. Deliberately one character and mnemonic.</summary>
        private static char Glyph(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit:      return '*';
                case MapSiteKind.OreDeposit:      return 'o';
                case MapSiteKind.RareMetals:      return 'R';
                case MapSiteKind.Wreck:           return 'w';
                case MapSiteKind.LavaTube:        return 'n';
                case MapSiteKind.Anomaly:         return '?';
                case MapSiteKind.SignalSource:    return '!';
                case MapSiteKind.SupplyDrop:      return 'd';
                case MapSiteKind.PreDeployedCache:return 'c';
                case MapSiteKind.HighGround:      return '^';
                default:                          return '.';
            }
        }

        /// <summary>Terrain shading for the background, lightest ground to roughest.</summary>
        private static char TerrainShade(TerrainKind terrain)
        {
            switch (terrain)
            {
                case TerrainKind.Plain:         return ' ';
                case TerrainKind.Highland:      return '-';
                case TerrainKind.CraterField:   return ':';
                case TerrainKind.VolcanicField: return '~';
                case TerrainKind.Canyon:        return '=';
                case TerrainKind.PolarMargin:   return '+';
                default:                        return ' ';
            }
        }

        /// <summary>
        /// Renders one map. <paramref name="revealAll"/> draws hidden sites too, which is
        /// what you want when auditing a generator and exactly what you do NOT want when
        /// checking what the player can see.
        /// </summary>
        public static void Draw(ColonyMap map, bool revealAll = true)
        {
            List<MapSite> sites = map.Sites.Where(s => revealAll || s.IsKnown).ToList();
            if (sites.Count == 0) { Console.WriteLine("  (no sites)"); return; }

            // Scale from world units to cells. The colony is the origin, so the extent is
            // the furthest site in either axis — keeping the origin centred rather than
            // fitting a bounding box, or the colony would drift off-centre on lopsided maps.
            double extent = Math.Max(1.0, sites.Max(s => Math.Max(Math.Abs(s.X), Math.Abs(s.Y))));

            char[,] grid = new char[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    grid[y, x] = ' ';

            // --- Background: terrain regions, drawn first so sites overwrite them. ---
            foreach (MapRegion region in map.Regions)
            {
                int cx = ToCol(region.X, extent), cy = ToRow(region.Y, extent);
                char shade = TerrainShade(region.Terrain);
                if (shade == ' ') continue;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (x < 0 || x >= Width || y < 0 || y >= Height) continue;
                        if (grid[y, x] == ' ') grid[y, x] = shade;
                    }
            }

            // --- Sites. Later sites win a tie; collisions are reported below, not hidden. ---
            int overlaps = 0;
            foreach (MapSite s in sites)
            {
                int x = ToCol(s.X, extent), y = ToRow(s.Y, extent);
                if (x < 0 || x >= Width || y < 0 || y >= Height) continue;

                char glyph = Glyph(s.Kind);
                // An unsurveyed site reads as a rumour; a claimed one is somebody else's.
                if (!revealAll && s.State == MapSiteState.Detected) glyph = char.ToLowerInvariant(glyph);
                if (s.State == MapSiteState.RivalClaimed) glyph = 'X';

                if (grid[y, x] != ' ' && !char.IsPunctuation(grid[y, x])) overlaps++;
                grid[y, x] = glyph;
            }

            // --- The colony, last, because nothing may cover it. ---
            grid[Height / 2, Width / 2] = '@';

            Console.WriteLine("  +" + new string('-', Width) + "+");
            for (int y = 0; y < Height; y++)
            {
                char[] row = new char[Width];
                for (int x = 0; x < Width; x++) row[x] = grid[y, x];
                Console.WriteLine("  |" + new string(row) + "|");
            }
            Console.WriteLine("  +" + new string('-', Width) + "+");
            Console.WriteLine("  @ colony   * ice   o ore   R rare   w wreck   n lava tube   ^ high ground");
            Console.WriteLine("  ? anomaly  ! signal   d supply drop   c cache   X taken by the rival");
            Console.WriteLine("  terrain:  (blank) plain   - highland   : craters   ~ volcanic   = canyon   + polar");
            if (overlaps > 0)
                Console.WriteLine("  NOTE: " + overlaps + " site(s) landed on an already-occupied cell (render collision, not a map bug)");
        }

        private static int ToCol(double worldX, double extent)
        {
            return (int)Math.Round((Width / 2) + worldX / extent * (Width / 2 - 1));
        }

        private static int ToRow(double worldY, double extent)
        {
            // Screen rows grow downward; world Y grows up.
            return (int)Math.Round((Height / 2) - worldY / extent * (Height / 2 - 1));
        }

        /// <summary>Per-ring and per-kind breakdown — the numbers behind the picture.</summary>
        public static void Summarise(ColonyMap map)
        {
            Console.WriteLine();
            Console.WriteLine("  ring   sites   ice   ore   other   flight-only   mean yield");
            foreach (IGrouping<int, MapSite> g in map.Sites.GroupBy(s => s.Ring).OrderBy(g => g.Key))
            {
                List<MapSite> r = g.ToList();
                Console.WriteLine("  {0,4}   {1,5}   {2,3}   {3,3}   {4,5}   {5,11}   {6,10:F2}",
                    g.Key, r.Count,
                    r.Count(s => s.Kind == MapSiteKind.IceDeposit),
                    r.Count(s => s.Kind == MapSiteKind.OreDeposit),
                    r.Count(s => s.Kind != MapSiteKind.IceDeposit && s.Kind != MapSiteKind.OreDeposit),
                    r.Count(s => s.RequiresFlight),
                    r.Average(s => s.Yield));
            }

            Console.WriteLine();
            Console.WriteLine("  terrain mix: " + string.Join("   ", map.Sites
                .GroupBy(s => s.Terrain)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key + " " + g.Count())));
        }
    }
}
