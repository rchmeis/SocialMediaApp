using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IEventService : ICrud<Event, int>
    {
        public Task<GenericPaginatedResult<Event>> ReadAllUpcomingEventsAsync(PaginationOptions paginationOptions, bool? isSponsored, CancellationToken cancellationToken);
    }
}
