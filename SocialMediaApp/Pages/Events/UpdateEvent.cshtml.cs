using System.Collections.Specialized;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaAppLibrary.Models;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Validation;


namespace SocialMediaApp.Pages.Events
{
    /// <summary>
    /// Page model for creating a new event.
    /// Students can limit an event to their own institute, and events created by partners are automatically marked as sponsored.
    /// </summary>
    public class UpdateEventModel : PageModel
    {

        private readonly IStudentService _studentService;
        private readonly IEventService _eventService;
        private readonly IImageService _imageService;
        private readonly ICityService _cityService;

        public UpdateEventModel(IStudentService studentService, IEventService eventService, IImageService imageService, ICityService cityService)
        {
            _studentService = studentService;
            _eventService = eventService;
            _imageService = imageService;
            _cityService = cityService;
        }

        /// <summary>
        /// The values the user entered in the create event form.
        /// </summary>
        [BindProperty] 
        public InputModel Input { get; set; }
        
        public async Task<IActionResult> OnGetAsync(int eventId, CancellationToken cancellationToken)
        {
            Event? existingEvent = await _eventService.ReadByIdAsync(eventId, cancellationToken);
            if (existingEvent == null)
            {
                return NotFound();
            }

            // Pre-fill the form with the existing event data
            Input = new InputModel
            {
                Title = existingEvent.Title,
                Description = existingEvent.Description,
                EventStart = existingEvent.StartTime,
                EventEnd = existingEvent.EndTime,
                PostalCode = existingEvent.City?.PostalCode ?? string.Empty,
                IsForMyInstitute = existingEvent.Institute != null
            };

            return Page();
        }
        
        public async Task<IActionResult> OnPostAsync(int eventId, CancellationToken cancellationToken)
        {
            try
            {
                // Event must be in future
                if (Input.EventStart < DateTime.Now)
                {
                    ModelState.AddModelError("Input.EventStart", "Starttidspunktet kan ikke ligge i fortiden");
                    return Page();
                }

                // Event end time must be in future of start time
                if (Input.EventEnd <= Input.EventStart)
                {
                    ModelState.AddModelError("Input.EventEnd", "Sluttidspunktet skal være efter starttidspunktet");
                }
                
                // Event must not exceed 7 days
                if (Input.EventEnd - Input.EventStart > TimeSpan.FromDays(7))
                {
                    ModelState.AddModelError("Input.EventEnd", "Et event kan højst vare 7 dage");
                }
                
                // Checking if PostalCode Exists
                City? city = await _cityService.ReadByPostalCodeAsync(Input.PostalCode, cancellationToken);
                if (city == null)
                {
                    ModelState.AddModelError("Input.PostalCode", "Postnummeret findes ikke");
                    return Page();
                }
                
                if (!ModelState.IsValid)
                {
                    return Page();
                }
                
                // Getting user id and role status from claims
                int userId = User.GetUserId();
                bool isPartner = User.IsInRole(Role.Partner.ToString());

                Institute? institute = null;
                if (!isPartner && Input.IsForMyInstitute)
                {
                    Student? student = await _studentService.ReadByIdAsync(userId, cancellationToken);
                    institute = student?.Institute;
                }

                Event updatedEvent = new Event
                {
                    Title = Input.Title,
                    Description = Input.Description,
                    StartTime = Input.EventStart,
                    EndTime = Input.EventEnd,
                    City = new City { PostalCode = Input.PostalCode },
                    Institute = institute,
                    Images = new List<Image>()
                };
                
                // Putting image data into the event object from input fields
                foreach (IFormFile formFile in Input.Images ?? new())
                {
                    Image image = await _imageService.OptimizeImageAsync(formFile);
                    image.AltText = image.FileName;
                    updatedEvent.Images.Add(image);
                }

                await _eventService.UpdateAsync(eventId, updatedEvent, cancellationToken);

                TempData["Success"] = "Event er opdateret";
                return RedirectToPage("/Events/EventDetails", new { eventId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Der opstod en fejl under opdateringen af eventet. Prøv igen senere.";
                Console.WriteLine($"Error updating event with ID {eventId}: {ex.Message}");
                return Page();
            }
            
        }

        /// <summary>
        /// Holds the form fields for creating an event, along with their validation rules.
        /// </summary>
        public class InputModel
        {
            [Required( ErrorMessage = "Titel må ikke være tomt")]
            [MaxLength(255, ErrorMessage = "Indholdet må maks være 255 tegn langt")]
            public string Title { get; set; }
            
            [Required( ErrorMessage = "Beskrivelse må ikke være tomt")]
            [MinLength(10, ErrorMessage = "Indholdet skal være mindst 10 tegn langt")]
            [MaxLength(2000, ErrorMessage = "Indholdet må maks være 2000 tegn langt")]
            public string Description { get; set; }
            
            [Required( ErrorMessage = "Stat tid må ikke være tomt")]
            public DateTime EventStart { get; set; }
            
            [Required( ErrorMessage = "Slut tid må ikke være tomt")]
            public DateTime EventEnd { get; set; }
            
            [Required( ErrorMessage = "Postnummer må ikke være tomt")]
            public string PostalCode { get; set; }
            
            [ListCount(0, 4, ErrorMessage = "Du kan højst vedhæfte 4 billeder pr. opslag.")]
            [AllowedContentTypes(["image/jpg", "image/jpeg", "image/png", "image/webp"], ErrorMessage = "Alle billeder skal være i JPG, PNG eller WebP format.")]
            [MaxFileSize(5 * 1024 * 1024, ErrorMessage = "Alle billeder må højst være 5 MB.")]
            public List<IFormFile>? Images { get; set; }
            
            public bool IsForMyInstitute { get; set; }
        }
    }
}
