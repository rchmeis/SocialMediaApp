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
       
        public Task<Event> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<List<Event>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<Event?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<Event> UpdateAsync(int id, Event entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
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





        //DONT USE SYNC METHODS FOR DB CALLS
        public Event? ReadById(int id)
        {
            throw new NotImplementedException();
        }
        public Event Delete(int id)
        {
            throw new NotImplementedException();
        }
        public Event Write(Event entity)
        {
            throw new NotImplementedException();
        }
        public Event Update(int id, Event entity)
        {
            throw new NotImplementedException();
        }
        public List<Event> ReadAll()
        {
            throw new NotImplementedException();
        }
    }
}
