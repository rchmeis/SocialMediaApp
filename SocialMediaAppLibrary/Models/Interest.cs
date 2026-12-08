namespace SocialMediaAppLibrary.Models;

/// <summary>
/// Represents a user interest or topic tag within the application.
/// </summary>
public class Interest
{
    /// <summary>
    /// Gets or sets the unique identifier for the interest.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the interest.
    /// </summary>
    public string Name { get; set; }
}