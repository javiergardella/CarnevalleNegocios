using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CarnevalleNegocios.Infrastructure.Data;

public class CatalogSeeder
{
    public const string DemoCatalogSetting = "Seed:DemoCatalog";

    private readonly ApplicationDbContext _context;
    private readonly IPhotoStore _photoStore;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<CatalogSeeder> _logger;

    public CatalogSeeder(ApplicationDbContext context, IPhotoStore photoStore, IConfiguration configuration, IHostEnvironment environment, ILogger<CatalogSeeder> logger)
    {
        _context = context;
        _photoStore = photoStore;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        if (!await _context.Categories.AnyAsync())
        {
            await SeedCategoriesAsync();
        }

        if (_configuration.GetValue<bool>(DemoCatalogSetting) && !await _context.Listings.AnyAsync())
        {
            await SeedDemoListingsAsync();
        }
    }

    private async Task SeedCategoriesAsync()
    {
        for (var index = 0; index < Categories.Length; index++)
        {
            var seed = Categories[index];
            var category = new Category
            {
                Name = seed.Name,
                Slug = seed.Slug,
                Icon = seed.Icon,
                Description = seed.Description,
                SortOrder = index
            };

            for (var order = 0; order < seed.Attributes.Length; order++)
            {
                var attribute = seed.Attributes[order];

                category.Attributes.Add(new AttributeDefinition
                {
                    Key = attribute.Key,
                    Name = attribute.Name,
                    Type = attribute.Type,
                    Unit = attribute.Unit,
                    Options = attribute.Options?.ToList() ?? [],
                    IsFilter = attribute.IsFilter,
                    ShowOnCard = attribute.ShowOnCard,
                    SortOrder = order
                });
            }

            _context.Categories.Add(category);
        }

        await _context.SaveChangesAsync();
    }

    private async Task SeedDemoListingsAsync()
    {
        var categories = await _context.Categories.Include(c => c.Attributes).ToListAsync();
        var photoFolder = Path.Combine(_environment.ContentRootPath, "SeedData", "photos");
        var seeded = new List<(Listing Listing, int DaysAgo)>();

        foreach (var seed in DemoListings)
        {
            var category = categories.FirstOrDefault(c => c.Slug == seed.Category);

            if (category is null)
            {
                continue;
            }

            var listing = new Listing
            {
                Title = seed.Title,
                Category = category,
                Description = seed.Description,
                Price = seed.Price,
                Currency = seed.Currency,
                PriceNote = seed.PriceNote,
                Location = seed.Location,
                Status = seed.Status,
                IsFeatured = seed.Featured
            };

            foreach (var (key, value) in seed.Values)
            {
                var attribute = category.Attributes.FirstOrDefault(a => a.Key == key);

                if (attribute is not null)
                {
                    listing.AttributeValues.Add(new ListingAttributeValue { AttributeDefinition = attribute, Value = value });
                }
            }

            for (var number = 1; number <= seed.Photos; number++)
            {
                var path = Path.Combine(photoFolder, $"{seed.Image}-{number}.jpg");

                if (!File.Exists(path))
                {
                    _logger.LogWarning("Seed photo {Path} was not found.", path);
                    continue;
                }

                await using var file = File.OpenRead(path);
                var stored = await _photoStore.SaveAsync(file, CancellationToken.None);

                if (stored is not null)
                {
                    listing.Photos.Add(new ListingPhoto
                    {
                        ThumbnailName = stored.ThumbnailName,
                        MediumName = stored.MediumName,
                        SortOrder = listing.Photos.Count
                    });
                }
            }

            _context.Listings.Add(listing);
            seeded.Add((listing, seed.DaysAgo));
        }

        var first = new Inquiry
        {
            Listing = seeded.FirstOrDefault().Listing,
            ListingTitle = seeded.FirstOrDefault().Listing?.Title,
            Name = "Persona de ejemplo",
            Phone = "+54 9 000 000-0001",
            Email = "persona@example.com",
            Message = "Buenas tardes, quisiera coordinar una visita al campo.",
            Status = InquiryStatus.New
        };

        var second = new Inquiry
        {
            Name = "Otra persona de ejemplo",
            Phone = "+54 9 000 000-0002",
            Message = "Tengo un lote de vacas para vender, ¿cómo es el procedimiento para publicarlo?",
            Status = InquiryStatus.Handled
        };

        _context.Inquiries.AddRange(first, second);

        await _context.SaveChangesAsync();

        var now = DateTimeOffset.UtcNow;

        foreach (var (listing, daysAgo) in seeded)
        {
            listing.Created = now.AddDays(-daysAgo);
        }

        first.Created = now.AddDays(-1);
        second.Created = now.AddDays(-4);

        await _context.SaveChangesAsync();
    }

    private record AttributeSeed(string Key, string Name, AttributeType Type, string? Unit = null, string[]? Options = null, bool IsFilter = false, bool ShowOnCard = false);

    private record CategorySeed(string Name, string Slug, string Icon, string Description, AttributeSeed[] Attributes);

    private record ListingSeed(
        string Title,
        string Category,
        decimal? Price,
        string Location,
        int DaysAgo,
        int Photos,
        string Image,
        string Description,
        (string Key, string Value)[] Values,
        Currency Currency = Currency.USD,
        string? PriceNote = null,
        bool Featured = false,
        ListingStatus Status = ListingStatus.Published);

    private static readonly CategorySeed[] Categories =
    [
        new("Propiedades", "propiedades", "building-2", "Campos, casas, terrenos, locales y galpones.",
        [
            new("tipo", "Tipo", AttributeType.Select, Options: ["Campo", "Casa", "Quinta", "Departamento", "Terreno", "Local", "Galpón"], IsFilter: true, ShowOnCard: true),
            new("operacion", "Operación", AttributeType.Select, Options: ["Venta", "Alquiler"], IsFilter: true, ShowOnCard: true),
            new("hectareas", "Hectáreas", AttributeType.Number, Unit: "ha", IsFilter: true, ShowOnCard: true),
            new("aptitud", "Aptitud", AttributeType.Select, Options: ["Agrícola", "Ganadera", "Mixta"], IsFilter: true),
            new("superficieCubierta", "Superficie cubierta", AttributeType.Number, Unit: "m²", IsFilter: true),
            new("dormitorios", "Dormitorios", AttributeType.Number, IsFilter: true),
            new("escritura", "Escritura", AttributeType.Boolean)
        ]),
        new("Hacienda", "hacienda", "beef", "Lotes de invernada, cría y reproductores.",
        [
            new("categoria", "Categoría", AttributeType.Select, Options: ["Terneros", "Terneras", "Novillos", "Vaquillonas", "Vacas", "Toros"], IsFilter: true, ShowOnCard: true),
            new("raza", "Raza", AttributeType.Select, Options: ["Angus", "Hereford", "Braford", "Brangus", "Holando"], IsFilter: true, ShowOnCard: true),
            new("cantidad", "Cantidad", AttributeType.Number, Unit: "cabezas", IsFilter: true, ShowOnCard: true),
            new("pesoPromedio", "Peso promedio", AttributeType.Number, Unit: "kg", IsFilter: true),
            new("sanidad", "Sanidad", AttributeType.Text),
            new("trazabilidad", "Trazabilidad", AttributeType.Boolean, IsFilter: true)
        ]),
        new("Vehículos y maquinaria", "vehiculos-y-maquinaria", "tractor", "Camionetas, camiones, tractores e implementos.",
        [
            new("tipo", "Tipo", AttributeType.Select, Options: ["Camioneta", "Auto", "Camión", "Tractor", "Cosechadora", "Sembradora", "Pulverizadora", "Acoplado"], IsFilter: true, ShowOnCard: true),
            new("marca", "Marca", AttributeType.Text, ShowOnCard: true),
            new("modelo", "Modelo", AttributeType.Text),
            new("anio", "Año", AttributeType.Number, IsFilter: true, ShowOnCard: true),
            new("kilometros", "Kilómetros", AttributeType.Number, Unit: "km", IsFilter: true),
            new("horas", "Horas de uso", AttributeType.Number, Unit: "h", IsFilter: true)
        ])
    ];

    private static readonly ListingSeed[] DemoListings =
    [
        new("Campo mixto de 320 hectáreas", "propiedades", 2400000, "Zona rural, Córdoba", 2, 3, "campo-mixto",
            "Campo mixto con 70 % de superficie agrícola. Casa principal, galpón, manga y corrales. Dos molinos y aguadas en todos los potreros. Acceso por camino consolidado.",
            [("tipo", "Campo"), ("operacion", "Venta"), ("hectareas", "320"), ("aptitud", "Mixta"), ("superficieCubierta", "280"), ("escritura", "true")],
            Featured: true),
        new("Campo ganadero de 850 hectáreas", "propiedades", null, "Zona rural, La Pampa", 9, 3, "campo-ganadero",
            "Campo de cría con monte de caldén, seis potreros con alambrados en buen estado, tanque australiano y bebederos. Receptividad estimada de 300 vientres.",
            [("tipo", "Campo"), ("operacion", "Venta"), ("hectareas", "850"), ("aptitud", "Ganadera"), ("escritura", "true")]),
        new("Casa de tres dormitorios con patio", "propiedades", 135000, "Centro, Santa Fe", 5, 3, "casa",
            "Casa en una planta a cuatro cuadras de la plaza. Living comedor, cocina separada, tres dormitorios, dos baños, garaje para dos autos y patio con parrilla.",
            [("tipo", "Casa"), ("operacion", "Venta"), ("superficieCubierta", "165"), ("dormitorios", "3"), ("escritura", "true")],
            Featured: true),
        new("Galpón de 600 m² sobre ruta", "propiedades", 1800000, "Acceso norte, Buenos Aires", 14, 2, "galpon",
            "Galpón con portón para camiones, piso de hormigón, oficina, baño y playa de maniobras. Energía trifásica.",
            [("tipo", "Galpón"), ("operacion", "Alquiler"), ("superficieCubierta", "600")],
            Currency: Currency.ARS, PriceNote: "por mes"),
        new("Terreno de 12 x 30 en barrio residencial", "propiedades", 28000, "Barrio norte, Córdoba", 21, 2, "terreno",
            "Lote con todos los servicios sobre calle asfaltada. Apto para crédito.",
            [("tipo", "Terreno"), ("operacion", "Venta"), ("escritura", "true")]),
        new("120 terneros Angus de invernada", "hacienda", 2900, "Zona rural, Buenos Aires", 1, 3, "terneros",
            "Lote parejo, destetado hace 40 días, con dos dosis de vacuna contra enfermedades respiratorias y clostridiales. Se entrega con pesada en origen.",
            [("categoria", "Terneros"), ("raza", "Angus"), ("cantidad", "120"), ("pesoPromedio", "185"), ("sanidad", "Completa"), ("trazabilidad", "true")],
            Currency: Currency.ARS, PriceNote: "por kilo", Featured: true),
        new("60 vaquillonas Hereford preñadas", "hacienda", null, "Zona rural, La Pampa", 6, 3, "vaquillonas",
            "Vaquillonas de primera parición con preñez garantizada por tacto, servicio de toros de pedigree. Parición de primavera.",
            [("categoria", "Vaquillonas"), ("raza", "Hereford"), ("cantidad", "60"), ("pesoPromedio", "380"), ("sanidad", "Brucelosis y tuberculosis negativas"), ("trazabilidad", "true")]),
        new("8 toros Hereford de dos años", "hacienda", 4200, "Zona rural, Santa Fe", 12, 2, "toros",
            "Toros de cabaña con revisación completa, aptos para servicio. Se venden en conjunto o por unidad.",
            [("categoria", "Toros"), ("raza", "Hereford"), ("cantidad", "8"), ("pesoPromedio", "720"), ("sanidad", "Revisación completa")],
            PriceNote: "por cabeza"),
        new("200 novillos Brangus para terminación", "hacienda", 2650, "Zona rural, Córdoba", 17, 2, "novillos",
            "Novillos de recría a campo, listos para entrar a corral. Lote parejo, mansos.",
            [("categoria", "Novillos"), ("raza", "Brangus"), ("cantidad", "200"), ("pesoPromedio", "340"), ("trazabilidad", "false")],
            Currency: Currency.ARS, PriceNote: "por kilo"),
        new("Camioneta doble cabina 4x4 modelo 2021", "vehiculos-y-maquinaria", 32500, "Centro, Córdoba", 3, 2, "camioneta",
            "Único dueño, servicios oficiales al día, cubiertas nuevas. Lona marítima y enganche.",
            [("tipo", "Camioneta"), ("marca", "Marca de ejemplo"), ("modelo", "Doble cabina 4x4"), ("anio", "2021"), ("kilometros", "78000")],
            Featured: true),
        new("Tractor de 140 HP con duales", "vehiculos-y-maquinaria", 68000, "Zona rural, Buenos Aires", 8, 3, "tractor",
            "Tractor doble tracción con cabina, aire acondicionado, tres salidas hidráulicas y rodado dual trasero.",
            [("tipo", "Tractor"), ("marca", "Marca de ejemplo"), ("modelo", "140 HP"), ("anio", "2017"), ("horas", "4200")],
            Featured: true),
        new("Sembradora de grano grueso de 16 surcos", "vehiculos-y-maquinaria", 45000, "Zona rural, Santa Fe", 19, 3, "sembradora",
            "Sembradora a 52 cm con fertilización en línea, monitor de siembra y marcadores hidráulicos.",
            [("tipo", "Sembradora"), ("marca", "Marca de ejemplo"), ("modelo", "16 surcos"), ("anio", "2015")]),
        new("Camión con acoplado cerealero", "vehiculos-y-maquinaria", null, "Acceso sur, La Pampa", 25, 2, "camion",
            "Equipo completo listo para trabajar. Motor reparado con comprobantes, acoplado de tres ejes.",
            [("tipo", "Camión"), ("marca", "Marca de ejemplo"), ("modelo", "Tractor 6x2"), ("anio", "2012"), ("kilometros", "640000")]),
        new("Departamento de dos ambientes", "propiedades", 62000, "Centro, Buenos Aires", 0, 1, "depto",
            "Departamento al frente con balcón. Publicación en preparación.",
            [("tipo", "Departamento"), ("operacion", "Venta"), ("superficieCubierta", "48"), ("dormitorios", "1")],
            Status: ListingStatus.Draft)
    ];
}
