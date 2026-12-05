using Microsoft.AspNetCore.Mvc;

namespace SocialMediaAppLibrary.Models;

public sealed record FilterOptions
{
    /// <summary>
    /// Gets or sets the list of selected institute IDs for filtering posts.
    /// </summary>
    [ModelBinder(Name = "institute")]
    public List<int> SelectedInstituteIds { get; set; } = new List<int>();

    // /// <summary>
    // /// Gets or sets the list of selected fields of study IDs for filtering posts.
    // /// </summary>
    // [ModelBinder(Name = "fieldOfStudy")]
    // public List<int> SelectedFieldsOfStudyIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the list of selected course IDs for filtering posts.
    /// </summary>
    [ModelBinder(Name = "course")]
    public List<int> SelectedCourseIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the list of selected interest IDs for filtering posts.
    /// </summary>
    [ModelBinder(Name = "interest")]
    public List<int> SelectedInterestIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the search term for filtering posts.
    /// </summary>
    [ModelBinder(Name = "search")]
    public string SearchTerm { get; set; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="FilterOptions"/> record with default values.
    /// </summary>
    public FilterOptions() { }

    public override string ToString()
    {
        return
            $"SelectedInstituteIds: [{string.Join(", ", SelectedInstituteIds)}], " +
            // $"SelectedFieldsOfStudyIds: [{string.Join(", ", SelectedFieldsOfStudyIds)}], " +
            $"SelectedCourseIds: [{string.Join(", ", SelectedCourseIds)}], " +
            $"SelectedInterestIds: [{string.Join(", ", SelectedInterestIds)}], " +
            $"SearchTerm: {SearchTerm}";
    }
}
