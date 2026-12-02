using FluentAssertions;
using SensorAnalysis.Space.Core.Catalog;
using SensorAnalysis.Space.Core.World;
using Xunit;

namespace SensorAnalysis.Space.Core.Tests.Catalog;

/// <summary>Survey sample load, taxonomic mapping, and the anchored CatalogField initializer.</summary>
public sealed class AsteroidCatalogTests
{
    [Fact]
    public void EmbeddedMidBeltCatalog_HasTwoHundredClassifiedBodies()
    {
        var catalog = AsteroidCatalog.LoadEmbedded();
        catalog.Id.Should().Be(AsteroidCatalog.DefaultId);
        catalog.Objects.Should().HaveCount(200);
        catalog.Objects.Should().OnlyContain(o => o.DiameterKm > 0 && o.AAu >= 2.65 && o.AAu <= 2.95);
        catalog.Objects.Should().OnlyContain(o => o.SpecB != null || o.SpecT != null);
        catalog.Objects[0].Name.Should().Be("Ceres");
        AsteroidCatalog.EmbeddedIds().Should().Contain(AsteroidCatalog.DefaultId);
        for (var i = 1; i < catalog.Objects.Count; i++)
            catalog.Objects[i - 1].DiameterKm.Should().BeGreaterThanOrEqualTo(catalog.Objects[i].DiameterKm);
    }

    [Fact]
    public void Taxonomy_RefinesGenericXWithTholenMetalAndMapsCeresIdaAngelina()
    {
        AsteroidTaxonomy.Resolve("C", "G").Class.Should().Be("C");
        AsteroidTaxonomy.Resolve("S", "S").Class.Should().Be("S");
        AsteroidTaxonomy.Resolve("X", "M").Class.Should().Be("M");
        AsteroidTaxonomy.Resolve("Xe", "E").Class.Should().Be("E");
        AsteroidTaxonomy.Resolve("Xc", "P").Class.Should().Be("P");
        AsteroidTaxonomy.Resolve(null, "M").Class.Should().Be("M");

        var catalog = AsteroidCatalog.LoadEmbedded();
        var ceres = catalog.Objects.Single(o => o.Name == "Ceres");
        var psyche = catalog.Objects.Single(o => o.Name == "Psyche");
        var ida = catalog.Objects.Single(o => o.Name == "Ida");
        var angelina = catalog.Objects.Single(o => o.Name == "Angelina");

        AsteroidTaxonomy.Resolve(ceres.SpecB, ceres.SpecT).Class.Should().Be("C").And.Be(ceres.Class);
        AsteroidTaxonomy.Resolve(psyche.SpecB, psyche.SpecT).Class.Should().Be("M").And.Be(psyche.Class);
        AsteroidTaxonomy.Resolve(ida.SpecB, ida.SpecT).Class.Should().Be("S").And.Be(ida.Class);
        AsteroidTaxonomy.Resolve(angelina.SpecB, angelina.SpecT).Class.Should().Be("E").And.Be(angelina.Class);
        AsteroidTaxonomy.Of("M").Minerals.Should().Contain("nickel-iron");
        AsteroidTaxonomy.Color("S").Should().NotBe(AsteroidTaxonomy.Color("C"));
    }

    [Fact]
    public void CatalogField_SpawnsAnchoredTypedRocksThatStayPut()
    {
        var world = new SimWorld(new WorldOptions
        {
            Kind = WorldKind.CatalogField,
            CubesPerAxis = 24,
            CubeSize = 40,
            AsteroidCount = 80,
            AgentCount = 3
        }, seed: 11);

        world.Bodies.Should().HaveCount(80);
        world.Bodies.Should().OnlyContain(b =>
            b.ObjectType == "Asteroid" && b.IsAnchored && b.Mu == 0 && b.SpectralClass.Length > 0);
        world.Agents.Should().HaveCount(3);
        world.Bodies.Select(b => b.SpectralClass).Distinct().Should().HaveCountGreaterThan(4);
        world.Bodies.Should().Contain(b => b.Label.Contains("Ceres") && b.SpectralClass == "C");
        world.Bodies.Should().Contain(b => b.SpectralClass == "S");
        world.Bodies.Should().Contain(b => b.SpectralClass == "M");

        var before = world.Bodies.Select(b => b.Position).ToArray();
        for (var i = 0; i < 40; i++)
            world.Tick();

        for (var i = 0; i < world.Bodies.Count; i++)
            world.Bodies[i].Position.Should().Be(before[i]);
        world.Bodies.Should().OnlyContain(b => b.AngularVelocity.Length > 0);
    }

    [Fact]
    public void FieldPosition_SpreadsRadialAndLongitudeAcrossTheCube()
    {
        var catalog = AsteroidCatalog.LoadEmbedded();
        const double half = 480;
        var positions = catalog.Objects.Take(80).Select(o => AsteroidCatalog.FieldPosition(o, half)).ToArray();
        positions.Select(p => p.X).Max().Should().BeGreaterThan(80);
        positions.Select(p => p.X).Min().Should().BeLessThan(-80);
        positions.Select(p => p.Z).Max().Should().BeGreaterThan(100);
        positions.Select(p => p.Z).Min().Should().BeLessThan(-100);
        positions.Should().OnlyContain(p => Math.Abs(p.X) < half && Math.Abs(p.Y) < half && Math.Abs(p.Z) < half);
    }
}
