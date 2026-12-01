using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaApp.Security;

namespace SocialMediaApp.Pages.Events
{
    /// <summary>
    /// PageModel for the events overview page. Shows upcoming events one page at a time,
    /// with an optional filter for sponsored / non-sponsored events.
    /// </summary>
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IEventService _eventService;

        /// <summary>
        /// Initializes a new instance of the <see cref="IndexModel"/> class.
        /// </summary>
        /// <param name="logger">Logger used to record errors while loading events.</param>
        /// <param name="eventService">Service used to retrieve upcoming events.</param>
        public IndexModel(ILogger<IndexModel> logger, IEventService eventService)
        {
            _logger = logger;
            _eventService = eventService;
        }

        /// <summary>
        /// Number of events shown per page.
        /// </summary>
        private const int pageSize = 12;
        
        /// <summary>
        /// The current page of upcoming events, plus paging info (<c>HasMore</c>, <c>TotalCount</c>, <c>PageNumber</c>).
        /// </summary>
        public GenericPaginatedResult<Event> UpcommingEvents { get; set; } = new GenericPaginatedResult<Event>();
        
        /// <summary>
        /// The active filter: 1 = all events, 2 = sponsored only, 3 = non-sponsored only.
        /// Kept so the page links can carry the filter to the next page.
        /// </summary>
        public int EventFilter { get; set; } = 1;
        
        /// <summary>
        /// The signed-in user's ID, used to mark events the user is attending.
        /// 0 when no one is signed in, which never matches a real user.
        /// </summary>
        public int CurrentUserId { get; set; } = 0;
        
        /// <summary>
        /// Handles GET requests: reads the page number and filter from the query string
        /// and loads the matching page of upcoming events.
        /// </summary>
        /// <param name="pageNumber">The number of the page we're on</param>
        /// <param name="eventFilter">The filter for sponsored or non-sponsored events: 1 = all, 2 = sponsored, 3 = non-sponsored.</param>
        /// <param name="cancellationToken">Token used to cancel the operation if the request is aborted.</param>
        public async Task OnGetAsync(int pageNumber = 1, int eventFilter = 1, CancellationToken cancellationToken = default)
        {
            if (pageNumber < 1)
            {
                pageNumber = 1;
            }

            // remember it for the Forrige/Næste links
            EventFilter = eventFilter;   

            // All
            bool? isSponsored = null;    
            
            // Sponsored
            if (eventFilter == 2)
            {
                isSponsored = true;      
            }
            
            // Not Sponsored
            else if (eventFilter == 3)
            {
                isSponsored = false;     
            }
            
            if (User.Identity?.IsAuthenticated == true)
            {
                CurrentUserId = ClaimsPrincipalExtensions.GetUserId(User);
            }
            try
            {
                PaginationOptions paginationOptions = new PaginationOptions(pageNumber, pageSize);

                UpcommingEvents = await _eventService.ReadAllUpcomingEventsAsync(paginationOptions, isSponsored, cancellationToken);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Kunne ikke loade events, prøv igen senere";
                _logger.LogError(ex, "Couldn't load events");
            }
        }
    }
}
