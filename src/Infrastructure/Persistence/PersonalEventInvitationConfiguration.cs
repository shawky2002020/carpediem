using Carpediem.Modules.Events.Domain.Events;
using Carpediem.Modules.Events.Domain.StaffingCycles;
using Carpediem.Modules.Identity.Domain;
using Carpediem.Modules.Staffing.Domain.TeamSelection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Carpediem.Infrastructure.Persistence;

public sealed class PersonalEventInvitationConfiguration : IEntityTypeConfiguration<PersonalEventInvitation>
{
    public void Configure(EntityTypeBuilder<PersonalEventInvitation> builder)
    {
        builder.ToTable("PersonalEventInvitations", "staffing");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.StaffingCycleId, x.RecipientUserId }).IsUnique();
        builder.HasIndex(x => x.RecipientUserId);
        builder.HasOne<Event>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<StaffingCycle>().WithMany().HasForeignKey(x => x.StaffingCycleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<CarpediemUser>().WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<CarpediemUser>().WithMany().HasForeignKey(x => x.SentByUserId).OnDelete(DeleteBehavior.NoAction);
    }
}
