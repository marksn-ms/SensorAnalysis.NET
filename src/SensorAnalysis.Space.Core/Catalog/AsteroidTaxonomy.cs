namespace SensorAnalysis.Space.Core.Catalog;

/// <summary>
/// Bus–DeMeo / Tholen search tags, mineral analogs, and display colors for catalog asteroids.
/// Prefer SMASSII <c>spec_B</c>; Tholen <c>spec_T</c> fills gaps and refines a generic X into M, E, or P.
/// </summary>
public static class AsteroidTaxonomy
{
    /// <summary>Resolves a search class from SBDB spectral strings.</summary>
    /// <param name="specB">SMASSII / Bus–DeMeo type, or null.</param>
    /// <param name="specT">Tholen type, or null.</param>
    /// <returns>Class, complex, minerals, color, and bulk-density analog.</returns>
    public static AsteroidTaxon Resolve(string? specB, string? specT)
    {
        var b = Clean(specB);
        var t = Clean(specT);
        string cls;
        string complex;
        if (b is not null)
        {
            (cls, complex) = FromToken(b);
            if (cls == "X" && t is not null)
            {
                var (tholenClass, _) = FromToken(t);
                if (tholenClass is "M" or "E" or "P")
                    cls = tholenClass;
            }
        }
        else if (t is not null)
        {
            (cls, complex) = FromToken(t);
        }
        else
        {
            cls = "U";
            complex = "U";
        }

        return Of(cls, complex);
    }

    /// <summary>Looks up the taxon for an already-resolved search class letter.</summary>
    /// <param name="spectralClass">Catalog <c>class</c> tag (C, S, M, …).</param>
    /// <returns>Minerals, color, and density for that class. Unknown letters use the unclassified taxon.</returns>
    public static AsteroidTaxon Of(string? spectralClass) => Of(spectralClass, ComplexOf(spectralClass));

    /// <summary>RGB display color for a search class. Unclassified rocks are a muted gray-brown.</summary>
    /// <param name="spectralClass">Catalog class tag.</param>
    /// <returns>8-bit sRGB triple used by the Space viewport.</returns>
    public static (byte R, byte G, byte B) Color(string? spectralClass) => Of(spectralClass).Rgb;

    private static AsteroidTaxon Of(string? spectralClass, string complex)
    {
        var cls = string.IsNullOrWhiteSpace(spectralClass) ? "U" : spectralClass.Trim();
        return cls switch
        {
            "C" => new("C", "C", "carbonaceous chondrite analog; hydrated phyllosilicates; organics", 72, 86, 102, 1.4),
            "B" => new("B", "C", "carbonaceous; often dehydrated C; slightly brighter", 96, 124, 148, 1.5),
            "S" => new("S", "S", "olivine + orthopyroxene (ordinary chondrite)", 196, 148, 88, 2.7),
            "Q" => new("Q", "S", "fresh ordinary-chondrite silicates", 210, 164, 96, 2.7),
            "X" => new("X", "X", "metal / enstatite / primitive (spectrally degenerate)", 168, 172, 178, 3.2),
            "M" => new("M", "X", "nickel-iron metal", 186, 190, 198, 5.0),
            "E" => new("E", "X", "enstatite (aubrite analog)", 220, 214, 198, 3.5),
            "P" => new("P", "X", "primitive organics; very low albedo", 90, 78, 70, 1.4),
            "V" => new("V", "V", "basaltic pyroxene (HED meteorites)", 156, 176, 148, 3.0),
            "D" => new("D", "D", "red organics; anhydrous silicates", 118, 72, 58, 1.5),
            "T" => new("T", "D", "featureless red; organics", 128, 70, 78, 1.5),
            "A" => new("A", "A", "olivine-dominated", 200, 96, 52, 2.7),
            "K" => new("K", "K", "CO/CV chondrite silicates", 150, 108, 72, 2.6),
            "L" => new("L", "L", "red silicates; possible spinel", 168, 92, 70, 2.6),
            "R" => new("R", "R", "olivine + pyroxene (R-chondrite analog)", 180, 120, 90, 2.7),
            _ => new("U", complex is "U" or "" ? "U" : complex, "unclassified", 132, 124, 112, 2.0)
        };
    }

    private static string ComplexOf(string? spectralClass) => spectralClass switch
    {
        "C" or "B" => "C",
        "S" or "Q" => "S",
        "X" or "M" or "E" or "P" => "X",
        "V" => "V",
        "D" or "T" => "D",
        "A" => "A",
        "K" => "K",
        "L" => "L",
        "R" => "R",
        _ => "U"
    };

    private static (string Class, string Complex) FromToken(string token)
    {
        var t = new string(token.Where(char.IsLetter).ToArray());
        if (t.StartsWith("Cgh", StringComparison.Ordinal)) return ("C", "C");
        if (t.StartsWith("Cg", StringComparison.Ordinal)) return ("C", "C");
        if (t.StartsWith("Ch", StringComparison.Ordinal)) return ("C", "C");
        if (t.StartsWith("Cb", StringComparison.Ordinal)) return ("C", "C");
        if (t.StartsWith("Xc", StringComparison.Ordinal)) return ("X", "X");
        if (t.StartsWith("Xe", StringComparison.Ordinal)) return ("E", "X");
        if (t.StartsWith("Xk", StringComparison.Ordinal)) return ("X", "X");
        if (t.StartsWith("Sq", StringComparison.Ordinal)) return ("S", "S");
        if (t.StartsWith("Sr", StringComparison.Ordinal)) return ("S", "S");
        if (t.StartsWith("Sv", StringComparison.Ordinal)) return ("S", "S");
        if (t.StartsWith("Sk", StringComparison.Ordinal)) return ("S", "S");
        if (t.StartsWith("Sl", StringComparison.Ordinal)) return ("S", "S");
        if (t.StartsWith("Sa", StringComparison.Ordinal)) return ("S", "S");
        if (t.Length == 0) return ("U", "U");
        return t[0] switch
        {
            'C' => ("C", "C"),
            'B' or 'F' => ("B", "C"),
            'G' => ("C", "C"),
            'S' => ("S", "S"),
            'Q' => ("Q", "S"),
            'X' => ("X", "X"),
            'M' => ("M", "X"),
            'E' => ("E", "X"),
            'P' => ("P", "X"),
            'V' => ("V", "V"),
            'D' => ("D", "D"),
            'T' => ("T", "D"),
            'A' => ("A", "A"),
            'K' => ("K", "K"),
            'L' => ("L", "L"),
            'R' => ("R", "R"),
            'U' => ("X", "X"),
            _ => ("U", "U")
        };
    }

    private static string? Clean(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec))
            return null;
        var s = spec.Trim().TrimEnd(':').Trim();
        return s.Length == 0 ? null : s;
    }
}

/// <summary>Resolved taxonomic tag used for color, search, and a bulk-density analog.</summary>
/// <param name="Class">Search class (C, S, M, …).</param>
/// <param name="Complex">Broader complex (C, S, X, V, D, or a rare letter).</param>
/// <param name="Minerals">Meteorite / mineral analog sentence.</param>
/// <param name="R">Display red 0–255.</param>
/// <param name="G">Display green 0–255.</param>
/// <param name="B">Display blue 0–255.</param>
/// <param name="BulkDensity">Analog bulk density in g/cm³.</param>
public readonly record struct AsteroidTaxon(
    string Class,
    string Complex,
    string Minerals,
    byte R,
    byte G,
    byte B,
    double BulkDensity)
{
    /// <summary>Gets the 8-bit sRGB triple.</summary>
    public (byte R, byte G, byte B) Rgb => (R, G, B);
}
