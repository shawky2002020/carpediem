namespace Carpediem.Modules.Identity.Domain;

public sealed class LeaderProfile
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? School { get; set; }
    public bool SchoolNotApplicable { get; set; }
    public string? University { get; set; }
    public bool UniversityNotApplicable { get; set; }
    public string Skills { get; set; } = string.Empty;
    public string Languages { get; set; } = string.Empty;
    public DateTimeOffset? JoinedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

public sealed class ProfilePhoto
{
    public Guid UserId { get; set; }
    public byte[] Content { get; set; } = [];
    public string MediaType { get; set; } = "image/jpeg";
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}
