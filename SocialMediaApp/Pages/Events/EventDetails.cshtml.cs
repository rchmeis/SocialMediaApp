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

        /// <summary>
        /// Gets or sets the event being displayed.
        /// </summary>
        public Event EventDetails { get; set; } = new Event();

        /// <summary>
        /// Gets or sets the user ID of the currently signed-in user.
        /// </summary>
        public int LoggedInUserId { get; set; }

        public EventDetailsModel(IEventRepository eventRepository)
        {
            _eventRepository = eventRepository;
        }

        public void OnGet()
        {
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
    }
}
