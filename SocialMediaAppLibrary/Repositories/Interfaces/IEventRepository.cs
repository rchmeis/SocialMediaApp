using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    public interface IEventRepository : ICrud<Event, int>
    {
        public Task<GenericPaginatedResult<Event>> ReadAllUpcomingEventsAsync(PaginationOptions paginationOptions, bool? isSponsored, CancellationToken cancellationToken);
    }
}
