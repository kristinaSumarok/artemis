namespace LunarBase.Core.Environment;

/// <summary>
/// 2D grid coordinate on the Lunar South Pole surface map.
/// +X points East (Azimuth 0°), +Y points North (Azimuth 90°).
/// </summary>
public readonly record struct GridCoord(int X, int Y);

/// <summary>
/// Orbital neutron-spectrometer (LRO LEND) hint visible before rover/hopper recon.
/// </summary>
public enum OrbitalHydrogenHint
{
    None,
    Low,
    Medium,
    High
}

/// <summary>
/// A compass range [StartDeg, EndDeg] (0–360°) where surrounding terrain blocks
/// low-angle South Pole sunlight.
/// </summary>
public readonly record struct BlockedAzimuthArc
{
    public double StartDeg { get; }
    public double EndDeg { get; }

    public bool IsFullShadow => StartDeg <= 0.0 && EndDeg >= 360.0;

    public BlockedAzimuthArc(double startDeg, double endDeg)
    {
        if (startDeg < 0.0 || endDeg > 360.0 || startDeg >= endDeg)
            throw new ArgumentOutOfRangeException(
                nameof(startDeg),
                "Blocked arc must satisfy 0 <= StartDeg < EndDeg <= 360.");

        StartDeg = startDeg;
        EndDeg = endDeg;
    }
}

/// <summary>
/// Represents one 200m x 200m surface tile with LRO-style orbital data (known on Day 1)
/// and hidden ground-truth data (revealed only after rover/hopper scouting).
/// </summary>
public sealed class SurfaceTile
{
    public const double MaxLanderSlopeDeg = 5.0;
    public const double MaxHabitatSlopeDeg = 8.0;
    public const double MaxRoverSlopeDeg = 20.0;

    public GridCoord Coord { get; }
    public double ElevationMeters { get; }
    public double SlopeDeg { get; }
    public IReadOnlyList<BlockedAzimuthArc> BlockedArcs { get; }
    public bool HasDirectEarthLineOfSight { get; }
    public OrbitalHydrogenHint HydrogenHint { get; }
    public bool IsGroundTruthVerified { get; private set; }

    private readonly double _actualIceWeightPercent;
    private readonly bool _hasBoulderHazard;

    public double? ConfirmedIceWeightPercent => IsGroundTruthVerified ? _actualIceWeightPercent : null;
    public bool? HasBoulderHazard => IsGroundTruthVerified ? _hasBoulderHazard : null;
    public bool IsViableIceDeposit => IsGroundTruthVerified && _actualIceWeightPercent >= 2.0;
    public bool CanLandHere => SlopeDeg <= MaxLanderSlopeDeg && HasBoulderHazard != true;
    public bool CanDeployHabitat => SlopeDeg <= MaxHabitatSlopeDeg;
    public bool RequiresHopperForRecon => SlopeDeg > MaxRoverSlopeDeg;

    public double SunlitFraction
    {
        get
        {
            double blockedDeg = 0.0;
            foreach (var arc in BlockedArcs)
                blockedDeg += arc.EndDeg - arc.StartDeg;

            return Math.Clamp(1.0 - (blockedDeg / 360.0), 0.0, 1.0);
        }
    }

    public SurfaceTile(
        GridCoord coord,
        double elevationMeters,
        double slopeDeg,
        IReadOnlyList<BlockedAzimuthArc> blockedArcs,
        bool hasDirectEarthLineOfSight,
        OrbitalHydrogenHint hydrogenHint,
        double actualIceWeightPercent,
        bool hasBoulderHazard,
        bool isGroundTruthVerified = false)
    {
        Coord = coord;
        ElevationMeters = elevationMeters;
        SlopeDeg = slopeDeg;
        BlockedArcs = blockedArcs;
        HasDirectEarthLineOfSight = hasDirectEarthLineOfSight;
        HydrogenHint = hydrogenHint;
        _actualIceWeightPercent = Math.Clamp(actualIceWeightPercent, 0.0, 100.0);
        _hasBoulderHazard = hasBoulderHazard;
        IsGroundTruthVerified = isGroundTruthVerified;
    }

    public void VerifyGroundTruth()
    {
        IsGroundTruthVerified = true;
    }
}

/// <summary>
/// Heightmap-driven Lunar South Pole terrain grid (default 25x25 = 5 km x 5 km).
/// Supports both real NASA LRO LOLA JSON datasets (with pre-baked 50 km shadow masks)
/// and procedural terrain with automatic 360° horizon raycasting.
/// </summary>
public sealed class LunarSurfaceMap
{
    public const double DefaultTileSizeMeters = 200.0;
    public const double SolarElevationAngleDeg = 1.5;   // Lunar axial tilt at South Pole
    public const double EarthElevationAngleDeg = 5.0;   // Earth hovers ~5° above horizon at Azimuth 90° (North)
    public const double EarthAzimuthDeg = 90.0;

    private readonly SurfaceTile[,] _tiles;

    public string Name { get; }
    public string Source { get; }
    public int Width { get; }
    public int Height { get; }
    public double TileSizeMeters { get; }
    public GridCoord DefaultBaseCoord { get; }

    public double WidthMeters => Width * TileSizeMeters;
    public double HeightMeters => Height * TileSizeMeters;

    public SurfaceTile this[int x, int y] => _tiles[x, y];

    public SurfaceTile GetTile(GridCoord coord)
    {
        if (!IsInBounds(coord))
            throw new ArgumentOutOfRangeException(nameof(coord), $"Coordinate ({coord.X}, {coord.Y}) is outside map bounds.");

        return _tiles[coord.X, coord.Y];
    }

    public bool IsInBounds(GridCoord coord) =>
        coord.X >= 0 && coord.X < Width && coord.Y >= 0 && coord.Y < Height;

    public IEnumerable<SurfaceTile> AllTiles
    {
        get
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    yield return _tiles[x, y];
        }
    }

    /// <summary>Euclidean surface distance between two tiles in meters (used for cable runs & EVA/rover transit).</summary>
    public double GetDistanceMeters(GridCoord a, GridCoord b)
    {
        double dx = (a.X - b.X) * TileSizeMeters;
        double dy = (a.Y - b.Y) * TileSizeMeters;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    public LunarSurfaceMap(
        double[,] elevationGrid,
        OrbitalHydrogenHint[,]? hydrogenHints = null,
        double[,]? actualIceGrid = null,
        bool[,]? boulderGrid = null,
        double tileSizeMeters = DefaultTileSizeMeters,
        IReadOnlyList<BlockedAzimuthArc>[,]? precomputedBlockedArcs = null,
        GridCoord? defaultBaseCoord = null,
        string name = "Custom Lunar Sector",
        string source = "Procedural DEM")
    {
        Width = elevationGrid.GetLength(0);
        Height = elevationGrid.GetLength(1);
        TileSizeMeters = tileSizeMeters;
        Name = name;
        Source = source;
        DefaultBaseCoord = defaultBaseCoord ?? new GridCoord(Width / 4, Height / 4);
        _tiles = new SurfaceTile[Width, Height];

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                double slopeDeg = ComputeSlopeDeg(elevationGrid, x, y);
                var blockedArcs = precomputedBlockedArcs?[x, y] ?? ComputeBlockedArcs(elevationGrid, x, y);
                bool hasEarthLos = !IsRayBlocked(elevationGrid, x, y, EarthAzimuthDeg, EarthElevationAngleDeg);

                var hint = hydrogenHints?[x, y] ?? OrbitalHydrogenHint.None;
                double ice = actualIceGrid?[x, y] ?? 0.0;
                bool boulders = boulderGrid?[x, y] ?? false;

                _tiles[x, y] = new SurfaceTile(
                    coord: new GridCoord(x, y),
                    elevationMeters: elevationGrid[x, y],
                    slopeDeg: slopeDeg,
                    blockedArcs: blockedArcs,
                    hasDirectEarthLineOfSight: hasEarthLos,
                    hydrogenHint: hint,
                    actualIceWeightPercent: ice,
                    hasBoulderHazard: boulders);
            }
        }
    }

    /// <summary>Loads a LunarSurfaceMap directly from a real NASA LRO LOLA JSON file.</summary>
    public static LunarSurfaceMap LoadFromJson(string json) =>
        FromDataset(LunarMapDataset.FromJson(json));

    /// <summary>Constructs a LunarSurfaceMap from a validated LunarMapDataset.</summary>
    public static LunarSurfaceMap FromDataset(LunarMapDataset dataset)
    {
        dataset.Validate();

        int w = dataset.Width;
        int h = dataset.Height;

        var elev = new double[w, h];
        var hints = dataset.HydrogenHints is not null ? new OrbitalHydrogenHint[w, h] : null;
        var ice = dataset.ActualIceWeightPercent is not null ? new double[w, h] : null;
        var boulders = dataset.BoulderHazards is not null ? new bool[w, h] : null;
        var precomputedArcs = dataset.PrecomputedBlockedArcs is not null
            ? new IReadOnlyList<BlockedAzimuthArc>[w, h]
            : null;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                elev[x, y] = dataset.Elevations[y][x];

                if (hints is not null)
                    hints[x, y] = dataset.HydrogenHints![y][x];
                if (ice is not null)
                    ice[x, y] = dataset.ActualIceWeightPercent![y][x];
                if (boulders is not null)
                    boulders[x, y] = dataset.BoulderHazards![y][x];
                if (precomputedArcs is not null)
                {
                    var dtoArcs = dataset.PrecomputedBlockedArcs![y][x];
                    precomputedArcs[x, y] = dtoArcs
                        .Select(a => new BlockedAzimuthArc(a.StartDeg, a.EndDeg))
                        .ToList();
                }
            }
        }

        var map = new LunarSurfaceMap(
            elevationGrid: elev,
            hydrogenHints: hints,
            actualIceGrid: ice,
            boulderGrid: boulders,
            tileSizeMeters: dataset.TileSizeMeters,
            precomputedBlockedArcs: precomputedArcs,
            defaultBaseCoord: dataset.DefaultBaseCoord,
            name: dataset.Name,
            source: dataset.Source);

        map.GetTile(dataset.DefaultBaseCoord).VerifyGroundTruth();
        return map;
    }

    /// <summary>
    /// Generates a calibrated 25x25 (5 km x 5 km) Lunar South Pole sector modeled after the
    /// Shackleton–de Gerlache Connecting Ridge:
    /// - Flat touchdown plain at (6, 6)
    /// - Near sunlit ridge at (10, 4) (~900 m) and high peak at (18, 5) (~2.4 km)
    /// - Rover-accessible PSR crater centered at (17, 17) (~3.1 km)
    /// - Steep deep PSR pit at (21, 21) requiring a thruster hopper
    /// </summary>
    public static LunarSurfaceMap CreateShackletonRimMap(int seed = 42)
    {
        const int size = 25;
        var rng = new Random(seed);
        var defaultBase = new GridCoord(6, 6);

        var elev = new double[size, size];
        var hints = new OrbitalHydrogenHint[size, size];
        var ice = new double[size, size];
        var boulders = new bool[size, size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Base gently rolling lunar plain
                double h = (rng.NextDouble() - 0.5) * 5.0;

                // Near sunlit shoulder (~900 m SE of landing site) — Phase 1/2 VSAT candidate
                double distNearRidge = Math.Sqrt(Math.Pow(x - 10.0, 2) + Math.Pow(y - 4.0, 2));
                if (distNearRidge < 3.5)
                    h += (3.5 - distNearRidge) * 35.0;

                // High Connecting Ridge peak (~2.4 km East-Southeast) — near-continuous sunlight
                double distHighPeak = Math.Sqrt(Math.Pow(x - 18.0, 2) + Math.Pow(y - 5.0, 2));
                if (distHighPeak < 5.0)
                    h += (5.0 - distHighPeak) * 48.0;

                // Western hill casting realistic partial shadows across the landing plain
                double distWestHill = Math.Sqrt(Math.Pow(x - 1.5, 2) + Math.Pow(y - 12.0, 2));
                if (distWestHill < 4.5)
                    h += (4.5 - distWestHill) * 32.0;

                // Rover-accessible PSR Crater Alpha (~3.1 km NE, ~15° walls, 100% shadowed floor)
                double distPsrAlpha = Math.Sqrt(Math.Pow(x - 17.0, 2) + Math.Pow(y - 17.0, 2));
                if (distPsrAlpha < 5.0)
                    h -= (5.0 - distPsrAlpha) * 55.0;

                // Steep Deep PSR Pit (~4.2 km NE, >25° walls -> requires thruster hopper)
                double distDeepPit = Math.Sqrt(Math.Pow(x - 21.0, 2) + Math.Pow(y - 21.0, 2));
                if (distDeepPit < 2.8)
                    h -= (2.8 - distDeepPit) * 115.0;

                // Reliable flat touchdown plain around (5..7, 5..7)
                if (x >= 5 && x <= 7 && y >= 5 && y <= 7)
                    h = (rng.NextDouble() - 0.5) * 3.0;

                elev[x, y] = Math.Round(h, 1);

                // Orbital LEND hydrogen hints & hidden ground-truth water ice
                if (distDeepPit < 1.8)
                {
                    hints[x, y] = OrbitalHydrogenHint.High;
                    ice[x, y] = Math.Round(7.0 + (rng.NextDouble() * 2.5), 1);
                }
                else if (distPsrAlpha < 2.5)
                {
                    hints[x, y] = OrbitalHydrogenHint.High;
                    ice[x, y] = Math.Round(4.5 + (rng.NextDouble() * 3.0), 1);
                }
                else if (distPsrAlpha < 4.2)
                {
                    hints[x, y] = OrbitalHydrogenHint.Medium;
                    ice[x, y] = Math.Round(1.0 + (rng.NextDouble() * 2.0), 1);
                }
                else if (x == 4 && y == 17)
                {
                    // Intentional orbital false positive: High hydrogen hint, trace moisture only
                    hints[x, y] = OrbitalHydrogenHint.High;
                    ice[x, y] = 0.4;
                }
                else
                {
                    hints[x, y] = OrbitalHydrogenHint.None;
                    ice[x, y] = 0.0;
                }

                // Scattered hidden boulder hazards (never on the primary touchdown tile)
                boulders[x, y] = !(x == defaultBase.X && y == defaultBase.Y) && rng.NextDouble() < 0.10;
            }
        }

        var map = new LunarSurfaceMap(
            elevationGrid: elev,
            hydrogenHints: hints,
            actualIceGrid: ice,
            boulderGrid: boulders,
            tileSizeMeters: DefaultTileSizeMeters,
            defaultBaseCoord: defaultBase,
            name: "Shackleton–de Gerlache Connecting Ridge (5 km)",
            source: "Calibrated South Pole Synthetic DEM");

        map.GetTile(defaultBase).VerifyGroundTruth();
        return map;
    }

    private double ComputeSlopeDeg(double[,] elev, int x, int y)
    {
        int xPrev = Math.Max(0, x - 1);
        int xNext = Math.Min(Width - 1, x + 1);
        int yPrev = Math.Max(0, y - 1);
        int yNext = Math.Min(Height - 1, y + 1);

        double dxDist = (xNext - xPrev) * TileSizeMeters;
        double dyDist = (yNext - yPrev) * TileSizeMeters;

        double dzdx = dxDist > 0 ? (elev[xNext, y] - elev[xPrev, y]) / dxDist : 0.0;
        double dzdy = dyDist > 0 ? (elev[x, yNext] - elev[x, yPrev]) / dyDist : 0.0;

        double gradient = Math.Sqrt((dzdx * dzdx) + (dzdy * dzdy));
        return Math.Atan(gradient) * (180.0 / Math.PI);
    }

    private List<BlockedAzimuthArc> ComputeBlockedArcs(double[,] elev, int x, int y)
    {
        var blocked = new bool[360];
        int blockedCount = 0;

        for (int deg = 0; deg < 360; deg++)
        {
            if (IsRayBlocked(elev, x, y, deg, SolarElevationAngleDeg))
            {
                blocked[deg] = true;
                blockedCount++;
            }
        }

        if (blockedCount == 0)
            return [];

        if (blockedCount == 360)
            return [new BlockedAzimuthArc(0.0, 360.0)];

        var arcs = new List<BlockedAzimuthArc>();
        int start = -1;

        for (int deg = 0; deg < 360; deg++)
        {
            if (blocked[deg] && start == -1)
            {
                start = deg;
            }
            else if (!blocked[deg] && start != -1)
            {
                arcs.Add(new BlockedAzimuthArc(start, deg));
                start = -1;
            }
        }

        if (start != -1)
            arcs.Add(new BlockedAzimuthArc(start, 360.0));

        return arcs;
    }

    private bool IsRayBlocked(double[,] elev, int startX, int startY, double azimuthDeg, double targetElevationDeg)
    {
        double rad = azimuthDeg * (Math.PI / 180.0);
        double dirX = Math.Cos(rad);
        double dirY = Math.Sin(rad);
        double originElev = elev[startX, startY];

        double maxSteps = Math.Sqrt((Width * Width) + (Height * Height));

        for (double step = 1.0; step <= maxSteps; step += 1.0)
        {
            int sampleX = (int)Math.Round(startX + (dirX * step));
            int sampleY = (int)Math.Round(startY + (dirY * step));

            if (sampleX < 0 || sampleX >= Width || sampleY < 0 || sampleY >= Height)
                break;

            if (sampleX == startX && sampleY == startY)
                continue;

            double distMeters = step * TileSizeMeters;
            double deltaElev = elev[sampleX, sampleY] - originElev;
            double horizonAngleDeg = Math.Atan2(deltaElev, distMeters) * (180.0 / Math.PI);

            if (horizonAngleDeg > targetElevationDeg)
                return true;
        }

        return false;
    }
}