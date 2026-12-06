using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents an educational institution and its available courses.
    /// Value equality is determined by institution name and city name (case-insensitively)
    /// so entities can be matched across external identity sources as well as local records.
    /// </summary>
    public class Institute
    {
        /// <summary>
        /// Gets or sets the unique identifier for the institute.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the internet domain name associated with the institute.
        /// </summary>
        public string DomainName { get; set; }

        /// <summary>
        /// Gets or sets the display name of the institute.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the city where the institute is located.
        /// </summary>
        public City City { get; set; }

        /// <summary>
        /// Gets or sets the list of courses offered by the institute.
        /// </summary>
        public List<Course> Courses { get; set; } = new List<Course>();

        /// <summary>
        /// Determines whether the specified object is equal to the current <see cref="Institute"/>
        /// based on <see cref="Name"/> and <see cref="City.Name"/> using ordinal, case-insensitive comparison.
        /// </summary>
        /// <param name="obj">The object to compare with the current instance.</param>
        /// <returns><see langword="true"/> if <paramref name="obj"/> is an <see cref="Institute"/> with matching name and city name; otherwise, <see langword="false"/>.</returns>
        public override bool Equals(object? obj)
        {
            if (obj is not Institute other)
                return false;

            return string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(City?.Name, other.City?.Name, StringComparison.OrdinalIgnoreCase);
        }

        // Must match Equals so hash collections (HashSet, Dictionary, LINQ) bucket equal instances together.
        /// <summary>
        /// Returns a hash code consistent with <see cref="Equals(object?)"/> using uppercase invariant
        /// representations of <see cref="Name"/> and <see cref="City.Name"/>.
        /// </summary>
        /// <returns>A hash code for the current <see cref="Institute"/>.</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(
                Name?.ToUpperInvariant(),
                City?.Name?.ToUpperInvariant());
        }

        /// <summary>
        /// Determines whether two <see cref="Institute"/> instances are equal.
        /// </summary>
        /// <param name="left">The first institute to compare.</param>
        /// <param name="right">The second institute to compare.</param>
        /// <returns><see langword="true"/> if both instances are equal or both are <see langword="null"/>; otherwise, <see langword="false"/>.</returns>
        public static bool operator ==(Institute? left, Institute? right)
        {
            return object.Equals(left, right);
        }

        /// <summary>
        /// Determines whether two <see cref="Institute"/> instances are not equal.
        /// </summary>
        /// <param name="left">The first institute to compare.</param>
        /// <param name="right">The second institute to compare.</param>
        /// <returns><see langword="true"/> if the instances are not equal; otherwise, <see langword="false"/>.</returns>
        public static bool operator !=(Institute? left, Institute? right)
        {
            return !object.Equals(left, right);
        }
    }
}