using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;

namespace SocialMediaApp.Pages.Events
{
    public class EventDetailsModel : PageModel
    {
        private readonly IEventRepository _eventRepository;

        [BindProperty(SupportsGet = true)]
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the event being displayed.
        /// </summary>
        public Event EventDetails { get; set; } = new Event();

        /// <summary>
        /// Gets or sets the user ID of the currently signed-in user.
        /// </summary>
        public int LoggedInUserId { get; set; }       

        public bool IsEventEnded => EventDetails.EndTime <= DateTime.Now;
        public bool IsCreator => EventDetails.Creator?.Id == LoggedInUserId;
        public bool IsAttending => EventDetails.Attendees.ContainsKey(LoggedInUserId);

        public EventDetailsModel(IEventRepository eventRepository)
        {
            _eventRepository = eventRepository;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            try
            {
                EventDetails = await _eventRepository.ReadByIdAsync(EventId, cancellationToken);
                LoggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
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
                return RedirectToPage("/Events");
            }
            

        }

        // US-29: Tilmeld
        public async Task<IActionResult> OnPostRegisterAsync(int eventId, CancellationToken cancellationToken)
        {
            LoggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
            // TODO: Kald service/repository for tilmelding til eventId for LoggedInUserId
            return RedirectToPage("/Events/EventDetails", new { eventId });
        }

        // US-29: Afmeld
        public async Task<IActionResult> OnPostUnregisterAsync(int eventId, CancellationToken cancellationToken)
        {
            LoggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
            // TODO: Kald service/repository for afmelding fra eventId for LoggedInUserId
            return RedirectToPage("/Events/EventDetails", new { eventId });
        }

        public async Task<IActionResult> OnPostDeleteEventAsync(int eventId, CancellationToken cancellationToken)
        {
            LoggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);

            Event? eventToDelete = await _eventRepository.ReadByIdAsync(eventId, cancellationToken);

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
                Console.WriteLine($"Event with ID {eventId} has been deleted by user with ID {LoggedInUserId}.");
                // await _eventRepository.DeleteAsync(eventId, cancellationToken);
                TempData["SuccessMessage"] = "Eventet er nu blevet aflyst";
                return RedirectToPage("/Events/Index");
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Der opstod en fejl under aflysningen af eventet. Prøv igen senere.";
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
        }

        public string GetFormattedDateRange()
        {
            var dk = new System.Globalization.CultureInfo("da-DK");
            string startDate = EventDetails.StartTime.ToString("dddd d. MMMM yyyy", dk);
            string startTime = EventDetails.StartTime.ToString("HH:mm", dk);
            string endTime = EventDetails.EndTime.ToString("HH:mm", dk);

            if (EventDetails.StartTime.Date != EventDetails.EndTime.Date)
            {
                string endDate = EventDetails.EndTime.ToString("dddd d. MMMM yyyy", dk);
                return $"{startDate}, kl. {startTime} – {endDate}, kl. {endTime}";
            }

            return $"{startDate}, kl. {startTime}–{endTime}";
        }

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
