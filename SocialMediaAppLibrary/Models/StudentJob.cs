using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a student job posting created within the application.
    /// </summary>
    public class StudentJob
    {
        /// <summary>
        /// Gets or sets the unique identifier for the student job posting.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title or role of the job position.
        /// </summary>
        public string Position { get; set; }

        /// <summary>
        /// Gets or sets the detailed description of the job and its requirements.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the expected start date for the job, or <see langword="null"/> if flexible or unspecified.
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the application deadline date and time.
        /// </summary>
        public DateTime Deadline { get; set; }

        /// <summary>
        /// Gets or sets the summary information of the user or recruiter who posted the job.
        /// </summary>
        public UserSummary Recruiter { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the job posting was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the job posting was last updated, or <see langword="null"/> if never updated.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the job posting was soft-deleted, or <see langword="null"/> if active.
        /// </summary>
        public DateTime? DeletedAt { get; set; }
    }
}