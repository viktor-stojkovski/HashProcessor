using HashProcessor.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HashProcessor.Data.Configurations;

public class HashCountConfiguration : IEntityTypeConfiguration<HashCount>
{
    public void Configure(EntityTypeBuilder<HashCount> builder)
    {
        builder.ToTable("hashCounts");

        builder.HasKey(x => x.Date);

        builder.Property(x => x.Date)
               .HasColumnName("Date")
               .HasColumnType("date")
               .ValueGeneratedNever()
               .IsRequired();

        builder.Property(x => x.Count)
               .HasColumnName("Count")
               .HasColumnType("bigint")
               .IsRequired();
    }
}
