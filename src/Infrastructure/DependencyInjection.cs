using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Infrastructure.Data;
using CarnevalleNegocios.Infrastructure.Data.Interceptors;
using CarnevalleNegocios.Infrastructure.Identity;
using CarnevalleNegocios.Infrastructure.Photos;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(Services.Database);
        Guard.Against.Null(connectionString, message: $"Connection string '{Services.Database}' not found.");

        builder.Services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        builder.Services.AddScoped<ISaveChangesInterceptor, DispatchDomainEventsInterceptor>();

        builder.Services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseSqlServer(connectionString);
            options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        builder.EnrichSqlServerDbContext<ApplicationDbContext>();

        builder.Services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        builder.Services.AddScoped<ApplicationDbContextInitialiser>();
        builder.Services.AddScoped<CatalogSeeder>();

        var photosConnection = builder.Configuration.GetConnectionString(Services.Photos);

        if (string.IsNullOrWhiteSpace(photosConnection))
        {
            builder.Services.AddSingleton<IPhotoStore>(
                new FileSystemPhotoStore(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "photos")));
        }
        else
        {
            var blobService = Uri.TryCreate(photosConnection, UriKind.Absolute, out var endpoint) && endpoint.Scheme.StartsWith("http")
                ? new BlobServiceClient(endpoint, new DefaultAzureCredential())
                : new BlobServiceClient(photosConnection);

            builder.Services.AddSingleton<IPhotoStore>(
                new AzureBlobPhotoStore(blobService.GetBlobContainerClient(Services.Photos)));
        }

        builder.Services.AddAuthentication(options =>
            {
                options.DefaultScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddIdentityCookies();

        builder.Services.AddAuthorizationBuilder();

        builder.Services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);

        builder.Services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<ApplicationRole>()
            .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddApiEndpoints();

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddTransient<IIdentityService, IdentityService>();
    }
}
