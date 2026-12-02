using System.Text.Json;
using System.Text.Json.Serialization;
using SensorAnalysis.Space.Core.Domain;

namespace SensorAnalysis.Space.Core.Catalog;

/// <summary>Loads a checked-in small-body survey sample and maps it into the wrapped cube.</summary>
public sealed class AsteroidCatalog
{
    /// <summary>Embedded resource id of the default middle-belt classified sample.</summary>
    public const string DefaultId = "mid-belt-mba-classified";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>Gets the catalog id (filename stem).</summary>
    public string Id { get; init; } = DefaultId;

    /// <summary>Gets the human-readable title.</summary>
    public string Title { get; init; } = "";

    /// <summary>Gets the provenance string (typically JPL SBDB).</summary>
    public string Source { get; init; } = "";

    /// <summary>Gets the source documentation URL when known.</summary>
    public string? SourceUrl { get; init; }

    /// <summary>Gets UTC retrieval time of the sample.</summary>
    public string? RetrievedUtc { get; init; }

    /// <summary>Gets the SBDB query that produced this file.</summary>
    public AsteroidCatalogQuery? Query { get; init; }

    /// <summary>Gets curator notes about selection bias and layout.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];

    /// <summary>Gets counts by taxonomic complex in the full file.</summary>
    public IReadOnlyDictionary<string, int> ComplexCounts { get; init; } =
        new Dictionary<string, int>();

    /// <summary>Gets counts by search class in the full file.</summary>
    public IReadOnlyDictionary<string, int> ClassCounts { get; init; } =
        new Dictionary<string, int>();

    /// <summary>Gets catalog rows, largest diameter first.</summary>
    public IReadOnlyList<AsteroidCatalogEntry> Objects { get; init; } = [];

    /// <summary>Loads an embedded JSON catalog by id (filename stem).</summary>
    /// <param name="id">Catalog id. Default: <see cref="DefaultId"/>.</param>
    /// <returns>Deserialized catalog.</returns>
    /// <exception cref="FileNotFoundException">No embedded resource matches <paramref name="id"/>.</exception>
    public static AsteroidCatalog LoadEmbedded(string? id = null)
    {
        var stem = string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();
        var name = FindResourceName(stem)
            ?? throw new FileNotFoundException($"Embedded asteroid catalog '{stem}' was not found.");

        var asm = typeof(AsteroidCatalog).Assembly;
        using var stream = asm.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded asteroid catalog '{stem}' could not be opened.");
        var catalog = JsonSerializer.Deserialize<AsteroidCatalog>(stream, JsonOptions)
            ?? throw new InvalidOperationException($"Catalog '{stem}' deserialized to null.");
        return catalog;
    }

    /// <summary>
    /// Lists filename stems of embedded JSON catalogs under <c>Data/</c>.
    /// Add or replace a <c>.json</c> file there to introduce a different test field.
    /// </summary>
    /// <returns>Catalog ids sorted by name.</returns>
    public static IReadOnlyList<string> EmbeddedIds()
    {
        const string folder = ".Data.";
        return typeof(AsteroidCatalog).Assembly.GetManifestResourceNames()
            .Where(n => n.Contains(folder, StringComparison.Ordinal) &&
                        n.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .Select(n =>
            {
                var start = n.LastIndexOf(folder, StringComparison.Ordinal) + folder.Length;
                return n[start..^".json".Length];
            })
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string? FindResourceName(string stem)
    {
        var suffix = $".{stem}.json";
        return typeof(AsteroidCatalog).Assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Maps heliocentric elements into a local co-moving box.
    /// X is semimajor-axis residual, Y is inclination residual, Z is unwrapped mean longitude.
    /// </summary>
    /// <param name="entry">Catalog row.</param>
    /// <param name="halfExtent">World half-edge used to scale the box.</param>
    /// <returns>World position before wrap.</returns>
    public static Vec3 FieldPosition(AsteroidCatalogEntry entry, double halfExtent)
    {
        const double a0 = 2.80;
        const double aHalf = 0.15;
        const double iMid = 6.0;
        const double iHalf = 6.0;
        var x = ((entry.AAu - a0) / aHalf) * halfExtent * 0.72;
        var y = ((entry.IDeg - iMid) / iHalf) * halfExtent * 0.48;
        var lambda = WrapDeg(entry.NodeDeg + entry.ArgPeriDeg + entry.MeanAnomalyDeg);
        var z = ((lambda - 180.0) / 180.0) * halfExtent * 0.85;
        return new Vec3(x, y, z);
    }

    /// <summary>Log-scaled visual radius so Ceres is a landmark without swallowing the cube.</summary>
    /// <param name="diameterKm">Catalog diameter in kilometers.</param>
    /// <returns>World-unit visual radius clamped to <c>[1.8, 16]</c>.</returns>
    public static double VisualRadius(double diameterKm)
    {
        var r = 1.8 + 5.5 * Math.Log10(Math.Max(diameterKm, 8.0) / 20.0);
        return Math.Clamp(r, 1.8, 16.0);
    }

    private static double WrapDeg(double deg)
    {
        var x = deg % 360.0;
        if (x < 0)
            x += 360.0;
        return x;
    }
}

/// <summary>SBDB filter used to pull the sample.</summary>
public sealed class AsteroidCatalogQuery
{
    /// <summary>Gets the JPL orbit-class code (MBA, IMB, …).</summary>
    public string? OrbitClass { get; init; }

    /// <summary>Gets the inclusive semimajor-axis window in au.</summary>
    public IReadOnlyList<double>? AAu { get; init; }

    /// <summary>Gets the maximum inclination in degrees.</summary>
    public double? InclinationDegMax { get; init; }

    /// <summary>Gets whether a diameter was required.</summary>
    public bool RequireDiameter { get; init; }

    /// <summary>Gets whether a spectral type was required.</summary>
    public bool RequireSpectrum { get; init; }

    /// <summary>Gets the SBDB sort key.</summary>
    public string? Sort { get; init; }

    /// <summary>Gets the row cap applied after the filter.</summary>
    public int Limit { get; init; }

    /// <summary>Gets how many SBDB rows matched before the cap.</summary>
    [JsonPropertyName("matchCount")]
    public int? MatchCount { get; init; }
}

/// <summary>One numbered asteroid from a survey sample.</summary>
public sealed class AsteroidCatalogEntry
{
    /// <summary>Gets the primary designation (usually the number).</summary>
    public string Pdes { get; init; } = "";

    /// <summary>Gets the IAU name when the body is named.</summary>
    public string? Name { get; init; }

    /// <summary>Gets semimajor axis in au.</summary>
    public double AAu { get; init; }

    /// <summary>Gets eccentricity.</summary>
    public double E { get; init; }

    /// <summary>Gets inclination in degrees.</summary>
    public double IDeg { get; init; }

    /// <summary>Gets longitude of the ascending node in degrees.</summary>
    public double NodeDeg { get; init; }

    /// <summary>Gets argument of perihelion in degrees.</summary>
    public double ArgPeriDeg { get; init; }

    /// <summary>Gets mean anomaly in degrees.</summary>
    public double MeanAnomalyDeg { get; init; }

    /// <summary>Gets absolute magnitude H.</summary>
    public double? H { get; init; }

    /// <summary>Gets effective diameter in kilometers.</summary>
    public double DiameterKm { get; init; }

    /// <summary>Gets geometric albedo when known.</summary>
    public double? Albedo { get; init; }

    /// <summary>Gets synodic rotation period in hours when known.</summary>
    public double? RotHours { get; init; }

    /// <summary>Gets the Tholen type when present.</summary>
    public string? SpecT { get; init; }

    /// <summary>Gets the SMASSII / Bus–DeMeo type when present.</summary>
    public string? SpecB { get; init; }

    /// <summary>Gets the resolved search class stored with the sample.</summary>
    public string Class { get; init; } = "U";

    /// <summary>Gets the resolved taxonomic complex stored with the sample.</summary>
    public string Complex { get; init; } = "U";

    /// <summary>Gets the mineral analog sentence stored with the sample.</summary>
    public string Minerals { get; init; } = "";

    /// <summary>Gets a display label such as <c>16 Psyche</c>.</summary>
    [JsonIgnore]
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Name) ? Pdes : $"{Pdes} {Name}";
}
