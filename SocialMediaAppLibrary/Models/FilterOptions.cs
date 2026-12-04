namespace SocialMediaAppLibrary.Models;

public sealed record FilterOptions
{
    /// <summary>
    /// Gets or sets the list of selected institution IDs for filtering posts.
    /// </summary>
    public List<int> SelectedInstitutionIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the list of selected fields of study IDs for filtering posts.
    /// </summary>
    public List<int> SelectedFieldsOfStudyIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the list of selected course IDs for filtering posts.
    /// </summary>
    public List<int> SelectedCourseIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the list of selected interest IDs for filtering posts.
    /// </summary>
    public List<int> SelectedInterestIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the search term for filtering posts.
    /// </summary>
    public string SearchTerm { get; set; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="FilterOptions"/> record with default values.
    /// </summary>
    public FilterOptions() { }

    public override string ToString()
    {
        return
            $"SelectedInstitutionIds: [{string.Join(", ", SelectedInstitutionIds)}], " +
            $"SelectedFieldsOfStudyIds: [{string.Join(", ", SelectedFieldsOfStudyIds)}], " +
            $"SelectedCourseIds: [{string.Join(", ", SelectedCourseIds)}], " +
            $"SelectedInterestIds: [{string.Join(", ", SelectedInterestIds)}], " +
            $"SearchTerm: {SearchTerm}";
    }
}
