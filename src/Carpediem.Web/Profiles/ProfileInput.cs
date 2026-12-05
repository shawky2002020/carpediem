using Carpediem.Modules.Identity.Domain;

namespace Carpediem.Web.Profiles;

public sealed record ProfileInput(string FullName, string Phone, string Location, string? School,
    bool SchoolNotApplicable, string? University, bool UniversityNotApplicable, string Skills, string Languages)
{
    public static ProfileInput FromForm(IFormCollection form) => new(
        form["fullName"].ToString().Trim(), form["phone"].ToString().Trim(), form["location"].ToString().Trim(),
        form["school"].ToString().Trim(), bool.TryParse(form["schoolNotApplicable"], out var school) && school,
        form["university"].ToString().Trim(), bool.TryParse(form["universityNotApplicable"], out var university) && university,
        form["skills"].ToString().Trim(), form["languages"].ToString().Trim());

    public bool IsValid => Required(FullName, 200) && Required(Phone, 40) && Required(Location, 200) &&
        Required(Skills, 1000) && Required(Languages, 500) &&
        (SchoolNotApplicable ? string.IsNullOrWhiteSpace(School) : Required(School, 200)) &&
        (UniversityNotApplicable ? string.IsNullOrWhiteSpace(University) : Required(University, 200));

    private static bool Required(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Length <= max;

    public void Apply(LeaderProfile profile)
    {
        profile.FullName = FullName.Trim(); profile.Phone = Phone.Trim(); profile.Location = Location.Trim();
        profile.SchoolNotApplicable = SchoolNotApplicable; profile.School = SchoolNotApplicable ? null : School!.Trim();
        profile.UniversityNotApplicable = UniversityNotApplicable; profile.University = UniversityNotApplicable ? null : University!.Trim();
        profile.Skills = Skills.Trim(); profile.Languages = Languages.Trim(); profile.Version = Guid.NewGuid();
    }
}
