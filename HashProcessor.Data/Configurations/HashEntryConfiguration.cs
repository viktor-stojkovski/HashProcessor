using HashProcessor.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HashProcessor.Data.Configurations;

public class HashEntryConfiguration : IEntityTypeConfiguration<HashEntry>
{
    public void Configure(EntityTypeBuilder<HashEntry> builder)
    {
        builder.ToTable("hashes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .HasColumnName("Id");

        builder.Property(x => x.Sha1)
               .HasColumnName("Sha1")
               .HasMaxLength(40)
               .IsRequired();

        builder.Property(x => x.Date)
               .HasColumnName("Date")
               .HasColumnType("date")
               .IsRequired();

        builder.HasIndex(x => x.Date)
               .HasDatabaseName("IX_hashes_date");

        builder.Property(x => x.MessageId)
               .HasColumnName("MessageId")
               .HasColumnType("binary(16)")
               .IsRequired();

        builder.HasIndex(x => x.MessageId)
               .IsUnique()
               .HasDatabaseName("UX_hashes_messageId");
    }
}
