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
    public class CreateEventModel : PageModel
    {

        private readonly IStudentService _studentService;
        private readonly IEventService _eventService;
        private readonly IImageService _imageService;
        private readonly ILogger<CreateEventModel> _logger;
        private readonly ICityService _cityService;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreateEventModel"/> class.
        /// </summary>
        /// <param name="studentService">Service used to look up the logged-in student's institute.</param>
        /// <param name="eventService">Service used to save the new event.</param>
        /// <param name="imageService">Service used to optimize uploaded images before they are saved.</param>
        /// <param name="logger">Logger used to log errors when an event can't be created.</param>
        /// <param name="cityService">Service used to check that the postal code exists.</param>

        public CreateEventModel(IStudentService studentService, IEventService eventService, IImageService imageService, ILogger<CreateEventModel> logger, ICityService cityService)
        {
            _studentService = studentService;
            _eventService = eventService;
            _imageService = imageService;
            _logger = logger;
            _cityService = cityService;
        }
        
        /// <summary>
        /// The values the user entered in the create event form.
        /// </summary>
        [BindProperty] public inputModel Input { get; set; }
        
        /// <summary>
        /// Shows the empty create event form.
        /// </summary>
        public void OnGet(CancellationToken cancellationToken)
        {
        }

        /// <summary>
        /// Validates the form and creates the event, then redirects to the new event's details page.
        /// </summary>
        /// <remarks>
        /// <list type="number">
        /// <item><description>Checks that the start time is in the future, the end time is after the start time, and the event lasts at most 7 days.</description></item>
        /// <item><description>Checks that the postal code exists in the <c>cities</c> table.</description></item>
        /// <item><description>Reads the user ID and role from the claims. Partners' events are marked as sponsored.</description></item>
        /// <item><description>If a student checked "only for my institute", the student's institute is added to the event.</description></item>
        /// <item><description>Optimizes the uploaded images and saves the event through <see cref="IEventService"/>.</description></item>
        /// </list>
        /// </remarks>
        /// <param name="cancellationToken">Token used to cancel the operation if the request is aborted.</param>
        /// <returns>
        /// A redirect to <c>/Events/EventDetails</c> when the event is created,
        /// or the same page with validation errors or an error message if it fails.
        /// </returns>
        public async Task<IActionResult> OnPostCreateEventAsync(CancellationToken cancellationToken)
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
                
                // getting user id and role status from claims
                int userId = User.GetUserId();
                bool isPartner = User.IsInRole(Role.Partner.ToString());

                Institute? institute = null;
                if (!isPartner && Input.IsForMyInstitute)
                {
                    Student? student = await _studentService.ReadByIdAsync(userId, cancellationToken);
                    institute = student?.Institute;
                }

                Event newEvent = new Event
                {
                    Title = Input.Title,
                    Description = Input.Description,
                    StartTime = Input.EventStart,
                    EndTime = Input.EventEnd,
                    Creator = new UserSummary { Id = userId },
                    IsSponsored = isPartner,
                    Institute = institute,
                    City = new City { PostalCode = Input.PostalCode },
                };
                
                // Putting image data into the event object from input fields
                foreach (IFormFile formFile in Input.Images ?? new())
                {
                    Image image = await _imageService.OptimizeImageAsync(formFile);
                    image.AltText = image.FileName;
                    newEvent.Images.Add(image);
                }

                await _eventService.WriteAsync(newEvent, cancellationToken);

                TempData["Success"] = "Event er oprettet";
                return RedirectToPage("/Events/EventDetails", new { eventId = newEvent.Id });            }
            catch (Exception ex)
            {
                TempData["Error"] = "Kunne ikke oprette nyt event, prøv igen senere";
                _logger.LogError(ex, "Couldn't create event");
                return Page();
            }
            
        }

        /// <summary>
        /// Holds the form fields for creating an event, along with their validation rules.
        /// </summary>
        public class inputModel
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
