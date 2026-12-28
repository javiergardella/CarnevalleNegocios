using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Application.Listings.Queries.SearchListings;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;
using NUnit.Framework;
using Shouldly;

namespace CarnevalleNegocios.Application.UnitTests.Listings;

public class ListingFilterTests
{
    private List<Listing> _listings = null!;

    [SetUp]
    public void SetUp()
    {
        var fields = new Category { Id = 1, Name = "Propiedades", Slug = "propiedades" };
        fields.Attributes.Add(new AttributeDefinition { Id = 1, Key = "hectareas", Type = AttributeType.Number });
        fields.Attributes.Add(new AttributeDefinition { Id = 2, Key = "aptitud", Type = AttributeType.Select });

        var cattle = new Category { Id = 2, Name = "Hacienda", Slug = "hacienda" };
        cattle.Attributes.Add(new AttributeDefinition { Id = 3, Key = "raza", Type = AttributeType.Select });
        cattle.Attributes.Add(new AttributeDefinition { Id = 4, Key = "sanidad", Type = AttributeType.Text });

        _listings =
        [
            Create(1, "Campo mixto", fields, 2400000, "Zona rural, Córdoba", true, 2, (1, "320"), (2, "Mixta")),
            Create(2, "Campo ganadero", fields, null, "Zona rural, La Pampa", false, 9, (1, "850"), (2, "Ganadera")),
            Create(3, "Terneros de invernada", cattle, 2900, "Zona rural, Buenos Aires", true, 1, (3, "Angus"), (4, "Vacunación completa")),
            Create(4, "Toros de cabaña", cattle, 4200, "Zona rural, Santa Fe", false, 12, (3, "Hereford"))
        ];
    }

    [Test]
    public void ShouldReturnNewestFirstByDefault()
    {
        Ids(new SearchListingsQuery()).ShouldBe([3, 1, 2, 4]);
    }

    [Test]
    public void ShouldFilterByCategorySlug()
    {
        Ids(new SearchListingsQuery { Category = "hacienda" }).ShouldBe([3, 4]);
    }

    [Test]
    public void ShouldMatchEveryWordIgnoringAccentsAndCase()
    {
        Ids(new SearchListingsQuery { Q = "CAMPO cordoba" }).ShouldBe([1]);
    }

    [Test]
    public void ShouldSearchInAttributeValues()
    {
        Ids(new SearchListingsQuery { Q = "hereford" }).ShouldBe([4]);
    }

    [Test]
    public void ShouldFilterByLocationIgnoringAccents()
    {
        Ids(new SearchListingsQuery { Location = "cordoba" }).ShouldBe([1]);
    }

    [Test]
    public void ShouldExcludeListingsWithoutPriceFromPriceFilters()
    {
        Ids(new SearchListingsQuery { MinPrice = 3000 }).ShouldBe([1, 4]);
        Ids(new SearchListingsQuery { MaxPrice = 3000 }).ShouldBe([3]);
    }

    [Test]
    public void ShouldFilterFeatured()
    {
        Ids(new SearchListingsQuery { Featured = true }).ShouldBe([3, 1]);
    }

    [Test]
    public void ShouldFilterByExactAttributeValue()
    {
        Ids(new SearchListingsQuery { Category = "hacienda", Attributes = Filters(("raza", "Angus")) }).ShouldBe([3]);
    }

    [Test]
    public void ShouldFilterByNumericRange()
    {
        Ids(new SearchListingsQuery { Attributes = Filters(("hectareas.min", "300"), ("hectareas.max", "500")) }).ShouldBe([1]);
    }

    [Test]
    public void ShouldFilterTextAttributesByContent()
    {
        Ids(new SearchListingsQuery { Attributes = Filters(("sanidad", "vacunacion")) }).ShouldBe([3]);
    }

    [Test]
    public void ShouldSortByPriceLeavingListingsWithoutPriceLast()
    {
        Ids(new SearchListingsQuery { Sort = "priceAsc" }).ShouldBe([3, 4, 1, 2]);
        Ids(new SearchListingsQuery { Sort = "priceDesc" }).ShouldBe([1, 4, 3, 2]);
    }

    [Test]
    [TestCase("Campo mixto de 320 hectáreas", "campo-mixto-de-320-hectareas")]
    [TestCase("  Galpón de 600 m² sobre ruta ", "galpon-de-600-m-sobre-ruta")]
    [TestCase("Ñandú & Cía.", "nandu-cia")]
    public void ShouldSlugify(string value, string expected)
    {
        TextNormalizer.Slugify(value).ShouldBe(expected);
    }

    private int[] Ids(SearchListingsQuery query)
    {
        return ListingFilter.Apply(_listings, query).Select(l => l.Id).ToArray();
    }

    private static Dictionary<string, string> Filters(params (string Key, string Value)[] filters)
    {
        return filters.ToDictionary(f => f.Key, f => f.Value);
    }

    private static Listing Create(int id, string title, Category category, decimal? price, string location, bool featured, int daysAgo, params (int AttributeId, string Value)[] values)
    {
        var listing = new Listing
        {
            Id = id,
            Title = title,
            Category = category,
            CategoryId = category.Id,
            Price = price,
            Location = location,
            IsFeatured = featured,
            Status = ListingStatus.Published,
            Created = new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero).AddDays(-daysAgo)
        };

        foreach (var (attributeId, value) in values)
        {
            listing.AttributeValues.Add(new ListingAttributeValue { AttributeDefinitionId = attributeId, Value = value });
        }

        return listing;
    }
}
