using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    public class Institute 
    {
        public int Id { get; set; }
        public string DomainName { get; set; }
        public string Name { get; set; }
        public City City { get; set; }
        public List<Course> Courses { get; set; } = new List<Course>();

        public override bool Equals(object? obj)
        {
            if (obj is not Institute other)
                return false;

            return Name == other.Name && City?.Name == other.City?.Name;
        }

        // Must match Equals so hash collections (HashSet, Dictionary, LINQ) bucket equal instances together.
        public override int GetHashCode()
        {
            return HashCode.Combine(Name, City?.Name);
        }

        public static bool operator ==(Institute? left, Institute? right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(Institute? left, Institute? right)
        {
            return !Equals(left, right);
        }
    }
}
