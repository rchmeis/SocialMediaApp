using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents an event created within the social media application.
    /// </summary>
    public class Event
    {
        /// <summary>
        /// Gets or sets the unique identifier for the event.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the summary information of the user who created the event.
        /// </summary>
        public UserSummary Creator { get; set; }

        /// <summary>
        /// Gets or sets the title of the event.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the city where the event takes place.
        /// </summary>
        public City City { get; set; }

        /// <summary>
        /// Gets or sets the detailed description of the event.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the scheduled start date and time of the event.
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// Gets or sets the scheduled end date and time of the event.
        /// </summary>
        public DateTime EndTime { get; set; }

        /// <summary>
        /// Gets or sets the list of images associated with the event.
        /// </summary>
        public List<Image> Images { get; set; } = new List<Image>();

        /// <summary>
        /// Gets or sets the optional educational institute associated with the event.
        /// </summary>
        public Institute? Institute { get; set; }

        /// <summary>
        /// Gets or sets the optional field of study relevant to the event.
        /// </summary>
        public string? FieldOfStudy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is sponsored.
        /// </summary>
        public bool IsSponsored { get; set; } = false;

        /// <summary>
        /// Gets or sets a dictionary of attending users keyed by their user identifier.
        /// </summary>
        public Dictionary<int, UserSummary> Attendees { get; set; } = new Dictionary<int, UserSummary>();

        /// <summary>
        /// Gets or sets the date and time when the event was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the event was soft-deleted, or <see langword="null"/> if active.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the event was last updated, or <see langword="null"/> if never updated.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }
}