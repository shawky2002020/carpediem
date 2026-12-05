using Carpediem.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Carpediem.Infrastructure.Persistence;

public sealed class LeaderProfileConfiguration : IEntityTypeConfiguration<LeaderProfile>
{
    public void Configure(EntityTypeBuilder<LeaderProfile> builder)
    {
        builder.ToTable("LeaderProfiles", "identity", table =>
        {
            table.HasCheckConstraint("CK_LeaderProfiles_School", "([SchoolNotApplicable] = 1 AND [School] IS NULL) OR ([SchoolNotApplicable] = 0 AND [School] IS NOT NULL AND LEN([School]) > 0)");
            table.HasCheckConstraint("CK_LeaderProfiles_University", "([UniversityNotApplicable] = 1 AND [University] IS NULL) OR ([UniversityNotApplicable] = 0 AND [University] IS NOT NULL AND LEN([University]) > 0)");
        });
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200).IsRequired();
        builder.Property(x => x.School).HasMaxLength(200);
        builder.Property(x => x.University).HasMaxLength(200);
        builder.Property(x => x.Skills).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Languages).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<CarpediemUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class ProfilePhotoConfiguration : IEntityTypeConfiguration<ProfilePhoto>
{
    public void Configure(EntityTypeBuilder<ProfilePhoto> builder)
    {
        builder.ToTable("ProfilePhotos", "identity", table => table.HasCheckConstraint("CK_ProfilePhotos_Normalized",
            "[MediaType] = 'image/jpeg' AND [Width] BETWEEN 1 AND 1024 AND [Height] BETWEEN 1 AND 1024 AND DATALENGTH([Content]) BETWEEN 1 AND 5242880"));
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.MediaType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<CarpediemUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
