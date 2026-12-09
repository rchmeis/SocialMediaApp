using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    public class ProfileEventsViewModel
    {
        public List<Event> Attending { get; set; } = new List<Event>();
        public List<Event> Created { get; set; } = new List<Event>();
    }
}
