using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IEventService : ICrud<Event, int>
    {
        public Task<GenericPaginatedResult<ProfileEventsViewModel>>GetProfileEventsAsync(int profileId, PaginationOptions options, CancellationToken cancellationToken);
        /// <summary>
        /// Registers a user for an event by inserting a row into <c>user_attends_event</c>.
        /// </summary>
        /// <param name="eventId">The identifier of the event.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns><see langword="true"/> if at least one row was inserted; otherwise <see langword="false"/>.</returns>
        public Task<bool> Register(int eventId, int userId, CancellationToken cancellationToken);

        /// <summary>
        /// Unregisters a user from an event by deleting the matching row from <c>user_attends_event</c>.
        /// </summary>
        /// <param name="eventId">The identifier of the event.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <param name="cancellationToken">Token used to cancel the operation if the request is aborted.</param>
        /// <returns><see langword="true"/> if at least one row was deleted; otherwise <see langword="false"/>.</returns>
        public Task<bool> Unregister(int eventId, int userId, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Event>> ReadAllUpcomingEventsAsync(PaginationOptions paginationOptions, bool? isSponsored, CancellationToken cancellationToken);
    }
}
