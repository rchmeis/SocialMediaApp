using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaApp.Pages.Events
{
    /// <summary>
    /// PageModel for the events overview page. Displays a paginated list of upcoming events
    /// with optional filtering by sponsorship status and role-based registration checks.
    /// </summary>
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IEventService _eventService;
        private readonly IStudentService _studentService;

        /// <summary>
        /// Initializes a new instance of the <see cref="IndexModel"/> class.
        /// </summary>
        /// <param name="logger">Logger used to record errors while loading events.</param>
        /// <param name="eventService">Service used to retrieve upcoming events.</param>
        /// <param name="studentService">Service used to retrieve student profile details.</param> // Manglende <param> tilføjet
        public IndexModel(ILogger<IndexModel> logger, IEventService eventService, IStudentService studentService)
        {
            _logger = logger;
            _eventService = eventService;
            _studentService = studentService;
        }

        /// <summary>
        /// Gets or sets the currently logged-in student profile, or <see langword="null"/> when the user is not a student.
        /// </summary>
        public Student? LoggedInStudent { get; set; }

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
        /// Gets or sets the set of event IDs that the currently logged-in student is registered for.
        /// </summary>
        public HashSet<int> AttendedEventIds { get; set; } = new();

        /// <summary>
        /// Determines whether the currently logged-in user is already attending the specified event.
        /// </summary>
        /// <param name="eventId">The unique identifier of the event to check.</param>
        /// <returns><see langword="true"/> if the user is registered for the event; otherwise, <see langword="false"/>.</returns>
        public bool IsAttendingEvent(int eventId) => AttendedEventIds.Contains(eventId);

        /// <summary>
        /// Determines whether the currently logged-in user is eligible to register for the specified event.
        /// </summary>
        /// <param name="eventItem">The event to evaluate registration eligibility for.</param>
        /// <returns>
        /// <see langword="true"/> if the user holds the <c>student</c> role, is not already attending,
        /// and satisfies any optional <see cref="Event.Institute"/> and <see cref="Event.FieldOfStudy"/> requirements;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        public bool CanRegisterFor(Event eventItem)
        {
            if (eventItem is null || !User.IsInRole((Role.Student.ToString())) || LoggedInStudent is null)
                return false;

            if (IsAttendingEvent(eventItem.Id))
                return false;

            bool matchesInstitute = eventItem.Institute is null
                || eventItem.Institute == LoggedInStudent.Institute;

            bool matchesFieldOfStudy = eventItem.FieldOfStudy is null
                || eventItem.FieldOfStudy == LoggedInStudent.Course?.FieldOfStudy;

            return matchesInstitute && matchesFieldOfStudy;
        }

        /// <summary>
        /// Handles HTTP GET requests for the events overview page and loads the requested page of upcoming events.
        /// </summary>
        /// <param name="pageNumber">The 1-based page number to load. Values less than 1 are normalized to <c>1</c>.</param>
        /// <param name="eventFilter">The sponsorship filter to apply (<c>1</c> = all, <c>2</c> = sponsored, <c>3</c> = non-sponsored).</param>
        /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
        /// <returns>
        /// The rendered page on success, a redirect to the sign-in page if the user or student profile is invalid,
        /// or a redirect back to <c>/Events/Index</c> if loading fails.
        /// </returns> // Manglende <returns> tilføjet
        public async Task<IActionResult> OnGetAsync(int pageNumber = 1, int eventFilter = 1, CancellationToken cancellationToken = default)
        {
            if (pageNumber < 1)
            {
                pageNumber = 1;
            }

            // remember it for the Forrige/Næste links
            EventFilter = eventFilter;

            //bool? isSponsored = eventFilter switch
            //{
            //    2 => true,
            //    3 => false,
            //    _ => null
            //};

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
            
          
            try
            {
                CurrentUserId = User.GetUserId();

                // Load the currently logged-in student if any, so we can check their institute and field of study.
                if (User.IsInRole(Role.Student.ToString()))
                {
                    Student student = await _studentService.ReadByIdAsync(CurrentUserId, cancellationToken);
                    if (student is null)
                    {
                        TempData["Error"] = "Der opstod en fejl med din brugerprofil. Prøv igen og kontakt systemadministrator hvis problemet fortsætter";
                        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        return RedirectToPage("/Account/SignIn");
                    }
                    LoggedInStudent = student;
                }
                
                PaginationOptions paginationOptions = new PaginationOptions(pageNumber, pageSize);

                UpcommingEvents = await _eventService.ReadAllUpcomingEventsAsync(paginationOptions, isSponsored, cancellationToken);
                
                if (LoggedInStudent is not null && UpcommingEvents.Items is not null)
                {
                    AttendedEventIds = UpcommingEvents.Items
                        .Where(e => e.Attendees is not null && e.Attendees.ContainsKey(LoggedInStudent.Id))
                        .Select(e => e.Id)
                        .ToHashSet();
                }
                return Page();
            }
            catch(UnauthorizedAccessException ex)
            {
                TempData["Error"] = "Du har ikke adgang til events, prøv at logge ind igen";
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToPage("/Account/SignIn");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Kunne ikke loade events, prøv igen senere";
                _logger.LogError(ex, "Couldn't load events");
                return RedirectToPage("/Events/Index");
            }
        }
    }
}
