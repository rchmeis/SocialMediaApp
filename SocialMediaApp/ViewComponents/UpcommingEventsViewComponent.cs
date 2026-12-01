using Microsoft.AspNetCore.Mvc;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaAppLibrary.Models;

namespace SocialMediaApp.ViewComponents
{
    /// <summary>
    /// View component that shows the next few upcoming events.
    /// Call it with <c>@await Component.InvokeAsync("UpcommingEvents", new { count = 3 })</c>.
    /// </summary>
    public class UpcommingEventsViewComponent : ViewComponent
    {
        private readonly IEventService _eventService;

        public UpcommingEventsViewComponent(IEventService eventService)
        {
            _eventService = eventService;
        }
        
        /// <summary>
        /// Retrieves the next upcoming events and renders them in the component's view.
        /// Used to show a small list of upcoming events in places such as a sidebar or the feed.
        /// </summary>
        /// <param name="count">How many upcoming events to show. Defaults to 3.</param>
        /// <param name="cancellationToken">Token used to cancel the operation if the request is aborted.</param>
        /// <returns>
        /// The component's default view with a list of up to <paramref name="count"/> upcoming events,
        /// ordered by start time, soonest first. Sponsored and non-sponsored events are both included.
        /// </returns>
        public async Task<IViewComponentResult> InvokeAsync(int count = 3, CancellationToken cancellationToken = default)
        {
            GenericPaginatedResult<Event> result = await _eventService.ReadAllUpcomingEventsAsync(
                new PaginationOptions(1, count),
                null,
                cancellationToken);

            return View(result.Items);
        }
        
    }
}