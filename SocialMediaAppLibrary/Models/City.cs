using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a city or locality along with its postal code.
    /// </summary>
    public class City
    {
        /// <summary>
        /// Gets or sets the unique identifier for the city.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the city.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the postal code associated with the city.
        /// </summary>
        public string PostalCode { get; set; }
    }
}