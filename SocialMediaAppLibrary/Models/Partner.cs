using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a partner organization account capable of posting student jobs.
    /// </summary>
    public class Partner : User
    {
        /// <summary>
        /// Gets or sets the official name of the partner organization.
        /// </summary>
        public string NameOfOrganisation { get; set; }

        /// <summary>
        /// Gets or sets the list of student jobs posted by the partner organization.
        /// </summary>
        public List<StudentJob> StudentJobs { get; set; } = new List<StudentJob>();
    }
}