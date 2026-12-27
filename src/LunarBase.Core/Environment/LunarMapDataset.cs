using System.Text.Json;
using System.Text.Json.Serialization;

namespace LunarBase.Core.Environment;

/// <summary>
/// Serializable compass shadow arc [StartDeg, EndDeg] for pre-baked NASA LOLA horizon masks.
/// </summary>
public readonly record struct BlockedArcDto(double StartDeg, double EndDeg);

/// <summary>
/// Portable JSON schema for real NASA LRO LOLA Lunar South Pole sectors (e.g., 25x25 = 5 km x 5 km).
/// All 2D grids use standard GIS row-major indexing: [y][x].
/// </summary>
public sealed class LunarMapDataset
{
    public string Name { get; set; } = "Shackleton-de Gerlache Connecting Ridge";
    public string Source { get; set; } = "NASA LRO LOLA";
    public int Width { get; set; }
    public int Height { get; set; }
    public double TileSizeMeters { get; set; } = LunarSurfaceMap.DefaultTileSizeMeters;
    public GridCoord DefaultBaseCoord { get; set; } = new(6, 6);

    /// <summary>Elevation in meters [y][x] from NASA LRO LOLA DEM.</summary>
    public double[][] Elevations { get; set; } = [];

    /// <summary>
    /// Optional pre-computed 360° shadow arcs [y][x] raycast offline against a wide 50 km LOLA DEM.
    /// If null, LunarSurfaceMap automatically computes local horizon shadows from Elevations.
    /// </summary>
    public BlockedArcDto[][][]? PrecomputedBlockedArcs { get; set; }

    /// <summary>Optional LRO LEND orbital hydrogen hints [y][x].</summary>
    public OrbitalHydrogenHint[][]? HydrogenHints { get; set; }

    /// <summary>Optional hidden ground-truth water-ice concentration (% wt) [y][x].</summary>
    public double[][]? ActualIceWeightPercent { get; set; }

    /// <summary>Optional hidden boulder hazard flags [y][x].</summary>
    public bool[][]? BoulderHazards { get; set; }

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public static LunarMapDataset FromJson(string json)
    {
        var dataset = JsonSerializer.Deserialize<LunarMapDataset>(json, JsonOptions)
            ?? throw new InvalidDataException("Failed to deserialize LunarMapDataset JSON.");

        dataset.Validate();
        return dataset;
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public void Validate()
    {
        if (Width <= 0 || Height <= 0)
            throw new InvalidDataException($"Invalid map dimensions: {Width}x{Height}.");
        if (TileSizeMeters <= 0)
            throw new InvalidDataException($"TileSizeMeters must be positive, got {TileSizeMeters}.");
        if (Elevations.Length != Height || Elevations.Any(row => row.Length != Width))
            throw new InvalidDataException($"Elevations array must match {Height} rows x {Width} columns.");
        if (DefaultBaseCoord.X < 0 || DefaultBaseCoord.X >= Width ||
            DefaultBaseCoord.Y < 0 || DefaultBaseCoord.Y >= Height)
            throw new InvalidDataException($"DefaultBaseCoord ({DefaultBaseCoord.X}, {DefaultBaseCoord.Y}) is out of bounds.");
    }
}