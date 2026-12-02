namespace SensorAnalysis.Space.Core.Domain;

/// <summary>A celestial or debris body that may source gravity and collide via a shield sphere.</summary>
public class Body : WorldObject
{
    /// <summary>Creates a spherical body with default mass 1.</summary>
    public Body()
    {
        ObjectType = "Body";
        Visual = VisualKind.Sphere;
        HasInertia = true;
    }

    /// <summary>
    /// Gets or sets the standard gravitational parameter μ = GM.
    /// Only bodies with μ &gt; 0 accelerate others; gravity uses this body as a source, not a test mass.
    /// </summary>
    public double Mu { get; set; }

    /// <summary>
    /// Gets or sets the distance beyond which this body's gravity is ignored (no periodic images).
    /// Default: 0 means "use the world cutoff".
    /// </summary>
    public double GravityCutoff { get; set; }

    /// <summary>Gets or sets the Bus–DeMeo-style search class (C, S, M, …). Empty when unknown.</summary>
    public string SpectralClass { get; set; } = "";

    /// <summary>Gets or sets the taxonomic complex (C, S, X, V, D, or a rare letter). Empty when unknown.</summary>
    public string SpectralComplex { get; set; } = "";

    /// <summary>Gets or sets the mineral / meteorite analog tag used for search tasks.</summary>
    public string Minerals { get; set; } = "";

    /// <summary>Gets or sets geometric albedo when known (0–1).</summary>
    public double? Albedo { get; set; }

    /// <summary>Gets or sets catalog diameter in kilometers when known.</summary>
    public double? DiameterKm { get; set; }

    /// <summary>Gets or sets the catalog primary designation (for example <c>16</c>).</summary>
    public string CatalogId { get; set; } = "";
}
