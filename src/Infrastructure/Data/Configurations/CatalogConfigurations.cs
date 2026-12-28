using CarnevalleNegocios.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarnevalleNegocios.Infrastructure.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Slug).HasMaxLength(120).IsRequired();
        builder.Property(c => c.Icon).HasMaxLength(50).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(500).IsRequired();

        builder.HasIndex(c => c.Slug).IsUnique();

        builder.HasMany(c => c.Attributes)
            .WithOne(a => a.Category)
            .HasForeignKey(a => a.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Listings)
            .WithOne(l => l.Category)
            .HasForeignKey(l => l.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AttributeDefinitionConfiguration : IEntityTypeConfiguration<AttributeDefinition>
{
    public void Configure(EntityTypeBuilder<AttributeDefinition> builder)
    {
        builder.Property(a => a.Key).HasMaxLength(50).IsRequired();
        builder.Property(a => a.Name).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Unit).HasMaxLength(20);

        builder.HasIndex(a => new { a.CategoryId, a.Key }).IsUnique();
    }
}

public class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.Property(l => l.Title).HasMaxLength(150).IsRequired();
        builder.Property(l => l.Description).HasMaxLength(4000).IsRequired();
        builder.Property(l => l.Price).HasPrecision(18, 2);
        builder.Property(l => l.Currency).HasConversion<string>().HasMaxLength(10);
        builder.Property(l => l.PriceNote).HasMaxLength(50);
        builder.Property(l => l.Location).HasMaxLength(150).IsRequired();
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(l => l.Status);

        builder.HasMany(l => l.AttributeValues)
            .WithOne(v => v.Listing)
            .HasForeignKey(v => v.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.Photos)
            .WithOne(p => p.Listing)
            .HasForeignKey(p => p.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ListingAttributeValueConfiguration : IEntityTypeConfiguration<ListingAttributeValue>
{
    public void Configure(EntityTypeBuilder<ListingAttributeValue> builder)
    {
        builder.Property(v => v.Value).HasMaxLength(300).IsRequired();

        builder.HasIndex(v => new { v.ListingId, v.AttributeDefinitionId }).IsUnique();

        builder.HasOne(v => v.AttributeDefinition)
            .WithMany()
            .HasForeignKey(v => v.AttributeDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ListingPhotoConfiguration : IEntityTypeConfiguration<ListingPhoto>
{
    public void Configure(EntityTypeBuilder<ListingPhoto> builder)
    {
        builder.Property(p => p.ThumbnailName).HasMaxLength(100).IsRequired();
        builder.Property(p => p.MediumName).HasMaxLength(100).IsRequired();
    }
}

public class InquiryConfiguration : IEntityTypeConfiguration<Inquiry>
{
    public void Configure(EntityTypeBuilder<Inquiry> builder)
    {
        builder.Property(i => i.ListingTitle).HasMaxLength(150);
        builder.Property(i => i.Name).HasMaxLength(100).IsRequired();
        builder.Property(i => i.Phone).HasMaxLength(50).IsRequired();
        builder.Property(i => i.Email).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Message).HasMaxLength(2000).IsRequired();
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(i => i.Listing)
            .WithMany()
            .HasForeignKey(i => i.ListingId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
