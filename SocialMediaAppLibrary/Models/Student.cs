using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a student user account with academic and profile details.
    /// </summary>
    public class Student : User
    {
        /// <summary>
        /// Gets or sets the student's first name.
        /// </summary>
        public string FirstName { get; set; }

        /// <summary>
        /// Gets or sets the student's last name.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the student has completed initial onboarding.
        /// </summary>
        public bool IsOnboarded { get; set; }

        /// <summary>
        /// Gets or sets the course the student is enrolled in.
        /// </summary>
        public Course Course { get; set; }

        /// <summary>
        /// Gets or sets the educational institute the student attends.
        /// </summary>
        public Institute Institute { get; set; }

        /// <summary>
        /// Gets or sets the list of interest tags selected by the student.
        /// </summary>
        public List<string> Interests { get; set; } = new List<string>();
    }
}