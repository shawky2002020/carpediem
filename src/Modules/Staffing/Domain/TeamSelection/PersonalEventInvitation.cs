namespace Carpediem.Modules.Staffing.Domain.TeamSelection;

public sealed class PersonalEventInvitation(
    Guid id, Guid eventId, Guid staffingCycleId, Guid recipientUserId, Guid sentByUserId, DateTimeOffset sentAt)
{
    public Guid Id { get; private set; } = id;
    public Guid EventId { get; private set; } = eventId;
    public Guid StaffingCycleId { get; private set; } = staffingCycleId;
    public Guid RecipientUserId { get; private set; } = recipientUserId;
    public Guid SentByUserId { get; private set; } = sentByUserId;
    public DateTimeOffset SentAt { get; private set; } = sentAt;
}
