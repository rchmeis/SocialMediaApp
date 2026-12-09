using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _eventRepository;
        public EventService(IEventRepository eventRepository)
        {
            _eventRepository = eventRepository;
        }
        
        /// <summary>
        /// Retrieves one page of upcoming events, optionally filtered by whether they are sponsored.
        /// An event counts as upcoming when it has not ended yet and is not deleted.
        /// Each event includes its creator, city, institute, field of study, attendees and images.
        /// </summary>
        /// <param name="paginationOptions">The page number and page size to retrieve.</param>
        /// <param name="isSponsored">
        /// <c>true</c> for only sponsored events, <c>false</c> for only non-sponsored events,
        /// or <c>null</c> for all events.
        /// </param>
        /// <param name="cancellationToken">Token used to cancel the operation if the request is aborted.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing the events on the requested page,
        /// whether more pages exist, and the total number of matching events.
        /// </returns>
        public Task<GenericPaginatedResult<Event>> ReadAllUpcomingEventsAsync(PaginationOptions paginationOptions, bool? isSponsored, CancellationToken cancellationToken)
        {
            return _eventRepository.ReadAllUpcomingEventsAsync(paginationOptions, isSponsored, cancellationToken);
        }
       
        /// <summary>
        /// Soft-deletes an event by setting its <c>deleted_at</c> timestamp and returns the updated event.
        /// </summary>
        /// <param name="id">The ID of the event to delete.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The deleted event.</returns>
        public async Task<Event> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            return await _eventRepository.DeleteAsync(id, cancellationToken);
        }

        public Task<List<Event>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<Event?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _eventRepository.ReadByIdAsync(id,  cancellationToken);
        }

        /// <summary>
        /// Updates an existing event with new data and returns the updated event.
        /// </summary>
        /// <param name="id">The ID of the event to update.</param>
        /// <param name="entity">The updated event data.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The updated event.</returns>
        public async Task<Event> UpdateAsync(int id, Event entity, CancellationToken cancellationToken)
        {
            return await _eventRepository.UpdateAsync(id, entity, cancellationToken);
        }
        
        /// <summary>
        /// Creates a new event, including its images and the creator as the first attendee.
        /// </summary>
        /// <param name="entity">The event to create. Must have a creator, title, description, start and end time, and a city with a postal code.</param>
        /// <param name="cancellationToken">Token used to cancel the database operation if the request is aborted.</param>
        /// <returns>The created <see cref="Event"/> with its new <see cref="Event.Id"/> set.</returns>
        /// <exception cref="Exception">Thrown when the event could not be saved to the database.</exception>
        public Task<Event> WriteAsync(Event entity, CancellationToken cancellationToken)
        {
            return _eventRepository.WriteAsync(entity, cancellationToken);
        }

        /// Inheritdoc />
        public Task<bool> Register(int eventId, int userId, CancellationToken cancellationToken)
        {
            return _eventRepository.Register(eventId, userId, cancellationToken);
        }

        /// Inheritdoc />
        public Task<bool> Unregister(int eventId, int userId, CancellationToken cancellationToken)
        {
            return _eventRepository.Unregister(eventId, userId, cancellationToken);
        }

        /// Inheritdoc />
        public Task<GenericPaginatedResult<ProfileEventsViewModel>> GetProfileEventsAsync(int profileId, PaginationOptions options, CancellationToken cancellationToken)
        {
            return _eventRepository.GetProfileEventsAsync(profileId, options, cancellationToken);
        }
    }
}
