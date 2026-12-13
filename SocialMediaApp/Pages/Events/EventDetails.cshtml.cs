using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Globalization;

namespace SocialMediaApp.Pages.Events
{
    /// <summary>
    /// PageModel for displaying event details, handling registration, and managing event deletion.
    /// </summary>
    public class EventDetailsModel : PageModel
    {
        private static readonly CultureInfo DanishCulture = new("da-DK");
        private readonly IEventService _eventService;
        private readonly IStudentService _studentService;

        /// <summary>
        /// Gets or sets the event identifier from the route or query string.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        public int EventId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        /// <summary>
        /// Gets or sets the event being displayed.
        /// </summary>
        public Event EventDetails { get; set; } = new Event();

        /// <summary>
        /// Gets or sets the user ID of the currently signed-in user.
        /// </summary>
        public int LoggedInUserId { get; set; }

        /// <summary>
        /// Gets or sets the currently logged-in student, if any.
        /// </summary>
        public Student LoggedInStudent { get; set; }

        /// <summary>
        /// Gets a value indicating whether the event has already ended.
        /// </summary>
        public bool IsEventEnded => EventDetails.EndTime <= DateTime.Now;

        /// <summary>
        /// Gets a value indicating whether the currently signed-in user is the event creator.
        /// </summary>
        public bool IsCreator => EventDetails.Creator?.Id == LoggedInUserId;

        /// <summary>
        /// Gets a value indicating whether the currently signed-in user is registered as an attendee.
        /// </summary>
        public bool IsAttending => EventDetails.Attendees.ContainsKey(LoggedInUserId);

        /// <summary>
        /// Initializes a new instance of the <see cref="EventDetailsModel"/> class.
        /// </summary>
        /// <param name="eventService">The service used to read and manage events.</param>
        /// <param name="studentService">The service used to read and manage students.</param>
        public EventDetailsModel(IEventService eventService, IStudentService studentService)
        {
            _eventService = eventService;
            _studentService = studentService;
        }

        /// <summary>
        /// Gets a value indicating whether the currently logged-in user can register for the event.
        /// </summary>
        /// <remarks>
        /// Returns <see langword="true"/> only if the user is not already attending, holds the <c>student</c> role,
        /// and satisfies any optional <see cref="Event.Institute"/> and <see cref="Event.FieldOfStudy"/> requirements.
        /// </remarks>
        public bool CanRegister
        {
            get
            {
                if (IsAttending || !User.IsInRole(Role.Student.ToString()) || LoggedInStudent == null)
                    return false;

                // If the event specifies an Institute, the student's Institute must match
                bool matchesInstitute = EventDetails.Institute == null
                    || EventDetails.Institute == LoggedInStudent.Institute;

                // If the event specifies a FieldOfStudy, the student's Course FieldOfStudy must match
                bool matchesFieldOfStudy = EventDetails.FieldOfStudy == null
                    || EventDetails.FieldOfStudy == LoggedInStudent.Course?.FieldOfStudy;

                return matchesInstitute && matchesFieldOfStudy;
            }
        }

        /// <summary>
        /// Loads the requested event and current user information for display.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The page result, or a redirect if the ID is invalid, not found, or an error occurs.</returns>
        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            if (EventId <= 0)
            {
                TempData["Error"] = "Ugyldigt event-ID";
                return RedirectToPage("/Events/Index");
            }

            try
            {
                LoggedInUserId = User.GetUserId();

                if (User.IsInRole(Role.Student.ToString()))
                {
                    Student? loggedInStudent = await _studentService.ReadByIdAsync(LoggedInUserId, cancellationToken);

                    if (loggedInStudent is null)
                    {
                        TempData["Error"] = "Der opstod en fejl med din brugerprofil. Prøv igen og kontakt systemadministrator hvis problemet fortsætter";
                        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        return RedirectToPage("/Account/SignIn");
                    }
                    LoggedInStudent = loggedInStudent;
                }
                
                Event? loadedEvent = await _eventService.ReadByIdAsync(EventId, cancellationToken);
                
                if (loadedEvent is null)
                {
                    TempData["Error"] = "Eventet findes ikke eller er aflyst.";
                    return RedirectToPage("/Events/Index");
                }

                EventDetails = loadedEvent;
                return Page();
            }
            catch(UnauthorizedAccessException ex)
            {
                TempData["Error"] = "Der opstod et problem med din brugerkonto - log ind igen og kontakt systemadministrator, hvis problemet fortsætter.";
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToPage("/Account/SignIn");
            }
            catch(Exception ex)
            {
                TempData["Error"] = "Der opstod en fejl ved læsning af eventet - prøv igen og kontakt systemadministrator, hvis problemet fortsætter";
                return RedirectToPage("/Events/Index");
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to register the currently authenticated student for the specified event.
        /// </summary>
        /// <param name="eventId">The unique identifier of the event to register for.</param>
        /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
        /// <returns>
        /// A redirect to <see cref="ReturnUrl"/> (if local) or the event details page on completion,
        /// <see cref="PageModel.Challenge()"/> if the user is unauthenticated,
        /// <see cref="PageModel.Forbid()"/> if the user does not meet registration requirements,
        /// or a redirect to the sign-in page if the user account or student profile is invalid.
        /// </returns>
        public async Task<IActionResult> OnPostRegisterAsync(int eventId, CancellationToken cancellationToken)
        {
            try
            {
                LoggedInUserId = User.GetUserId();

                Event? loadedEvent = await _eventService.ReadByIdAsync(eventId, cancellationToken);

                if (loadedEvent is null)
                {
                    TempData["Error"] = "Eventet findes ikke eller er aflyst.";
                    return RedirectToPage("/Events/Index");
                }

                EventDetails = loadedEvent;

                LoggedInStudent = await _studentService.ReadByIdAsync(LoggedInUserId, cancellationToken);
                
                if (LoggedInStudent is null)
                {
                    TempData["Error"] = "Der opstod en fejl med din brugerprofil. Prøv igen og kontakt systemadministrator hvis problemet fortsætter";
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return RedirectToPage("/Account/SignIn");
                }

                if (!CanRegister)
                    return Forbid();
                

                bool registrationSuccess = await _eventService.Register(eventId, LoggedInUserId, cancellationToken);
               
                if (registrationSuccess)
                {
                    TempData["Success"] = "Du er nu tilmeldt eventet.";
                }
                else
                {
                    TempData["Error"] = "Der opstod en fejl under registreringen - prøv igen og kontakt systemadministrator, hvis problemet fortsætter.";
                }

                if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                {
                    return LocalRedirect(ReturnUrl);
                }
               
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
            catch(UnauthorizedAccessException ex)
            {
                TempData["Error"] = "Der opstod et problem med din brugerkonto - log ind igen og kontakt systemadministrator, hvis problemet fortsætter.";
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToPage("/Account/SignIn");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Der opstod en fejl under registreringen - prøv igen og kontakt systemadministrator, hvis problemet fortsætter.";
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
        }

        /// <summary>
        /// Cancels the currently signed-in user's registration for the specified event.
        /// </summary>
        /// <param name="eventId">The identifier of the event to unregister from.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A redirect back to the event details page.</returns>
        public async Task<IActionResult> OnPostUnregisterAsync(int eventId, CancellationToken cancellationToken)
        {
            try
            {
                LoggedInUserId = User.GetUserId();
                bool unregistrationSuccess = await _eventService.Unregister(eventId, LoggedInUserId, cancellationToken);
                if (!unregistrationSuccess)
                {
                    TempData["Error"] = "Der opstod en fejl under afmeldingen - prøv igen og kontakt systemadministrator, hvis problemet fortsætter.";
                }

                if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                {
                    return LocalRedirect(ReturnUrl);
                }
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
            catch(UnauthorizedAccessException ex)
            {
                TempData["Error"] = "Der opstod et problem med din brugerkonto - log ind igen og kontakt systemadministrator, hvis problemet fortsætter.";
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToPage("/Account/SignIn");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Der opstod en fejl under afmeldingen - prøv igen og kontakt systemadministrator, hvis problemet fortsætter.";
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
        }

        /// <summary>
        /// Cancels (soft-deletes) the specified event if the signed-in user is its creator.
        /// </summary>
        /// <param name="eventId">The identifier of the event to cancel.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A redirect to the events overview on success, or NotFound/Forbid/redirect on failure.</returns>
        public async Task<IActionResult> OnPostDeleteEventAsync(int eventId, CancellationToken cancellationToken)
        {
            LoggedInUserId = User.GetUserId();

            Event? eventToDelete;                                     
            try                                                        
            {                                                          
                eventToDelete = await _eventService.ReadByIdAsync(eventId, cancellationToken);  
            }                                                          
            catch (Exception)                                          
            {                                                          
                TempData["Error"] = "Noget gik galt, prøv igen.";      
                return RedirectToPage("/Events/EventDetails", new { eventId });   
            }  

            if (eventToDelete == null)
            {
                return NotFound();
            }

            if (eventToDelete.Creator.Id != LoggedInUserId)
            {
                return Forbid();
            }

            try
            {
                await _eventService.DeleteAsync(eventId, cancellationToken);
                TempData["SuccessMessage"] = "Eventet er nu blevet aflyst";
                return RedirectToPage("/Events/Index");
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Der opstod en fejl under aflysningen af eventet. Prøv igen senere.";
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
        }

   

        /// <summary>
        /// Formats the event's start and end date/time in Danish.
        /// </summary>
        /// <returns>A formatted string representing the event schedule.</returns>
        public string GetFormattedDateRange()
        {
            string startDate = EventDetails.StartTime.ToString("dddd d. MMMM yyyy", DanishCulture);
            string startTime = EventDetails.StartTime.ToString("HH:mm", DanishCulture);
            string endTime = EventDetails.EndTime.ToString("HH:mm", DanishCulture);

            if (EventDetails.StartTime.Date != EventDetails.EndTime.Date)
            {
                string endDate = EventDetails.EndTime.ToString("dddd d. MMMM yyyy", DanishCulture);
                return $"{startDate}, kl. {startTime} – {endDate}, kl. {endTime}";
            }

            return $"{startDate}, kl. {startTime}–{endTime}";
        }

        /// <summary>
        /// Builds a human-readable target audience string from the event's institute and field of study.
        /// </summary>
        /// <returns>The formatted target audience description.</returns>
        public string GetTargetAudience()
        {
            bool hasInstitute = EventDetails.Institute != null;
            bool hasField = !string.IsNullOrWhiteSpace(EventDetails.FieldOfStudy);

            if (hasInstitute && hasField)
                return $"{EventDetails.Institute!.Name} – {EventDetails.FieldOfStudy}";
            if (hasInstitute)
                return EventDetails.Institute!.Name;
            if (hasField)
                return EventDetails.FieldOfStudy!;

            return "Alle velkomne";
        }

        /// <summary>
        /// Builds the image URL for an <see cref="Image"/> entity or returns a fallback URL when unavailable.
        /// </summary>
        /// <param name="image">The image metadata object.</param>
        /// <param name="fallbackUrl">The fallback URL used if the image or file name is missing.</param>
        /// <returns>A valid image endpoint URL or the fallback URL.</returns>
        public static string GetImageUrl(Image? image, string fallbackUrl = "/images/default-avatar.jpg")
        {
            if (image == null || image.Id <= 0 || string.IsNullOrWhiteSpace(image.FileName))
            {
                return fallbackUrl;
            }

            return $"/images/{image.Id}/{image.FileName}";
        }
    }
}
