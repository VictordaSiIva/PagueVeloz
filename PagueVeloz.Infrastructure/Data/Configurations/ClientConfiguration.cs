using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Infrastructure.Data.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("clients");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(c => c.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.OwnsOne(c => c.Cpf, cpf =>
        {
            cpf.Property(v => v.Value)
                .HasColumnName("cpf")
                .HasMaxLength(11)
                .IsRequired();

            cpf.HasIndex(v => v.Value)
                .IsUnique();
        });

        builder.OwnsOne(c => c.Email, email =>
        {
            email.Property(v => v.Value)
                .HasColumnName("email")
                .HasMaxLength(256)
                .IsRequired();
        });

        builder.Property(c => c.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at");

        builder.HasMany(c => c.Accounts)
            .WithOne()
            .HasForeignKey(a => a.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(c => c.DomainEvents);

        builder.Navigation(c => c.Accounts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
