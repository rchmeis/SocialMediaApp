using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaAppLibrary.Validation;
using System.ComponentModel.DataAnnotations;
using SocialMediaApp.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace SocialMediaApp.Pages.Account.Profile
{
    
    /// <summary>
    /// Page model for the edit profile page. Lets a signed-in student view their username,
    /// email and institute, and edit their first name, last name, bio and interests.
    /// </summary>
    public class EditProfileModel : PageModel
    {

        private readonly IStudentService _studentService;
        private readonly IInterestService _interestService;
        private readonly ILogger<EditProfileModel> _logger;
        private readonly IUserService _userService;
        private readonly IUserAuthenticationService _userAuthenticationService;

        public EditProfileModel(IStudentService studentService, ILogger<EditProfileModel> logger,
            IInterestService interestService, IUserService userService,
            IUserAuthenticationService userAuthenticationService)
        {
            _studentService = studentService;
            _logger = logger;
            _interestService = interestService;
            _userService = userService;
            _userAuthenticationService = userAuthenticationService;
        }
        
        /// <summary>Gets or sets the name of the student's institute. Display only.</summary>
        public string InstituteName { get; set; }

        /// <summary>Gets or sets the editable profile fields bound from the form.</summary>
        [BindProperty] public InputModel Input { get; set; } = new();

        /// <summary>Gets or sets all available interests shown as checkboxes. Display only.</summary>
        public List<Interest> AllInterests { get; set; } = new();
        
        /// <summary>Gets or sets the IDs of the interests the student has selected.</summary>
        [BindProperty] public List<int> SelectedInterestIds { get; set; } = new();
        
        /// <summary>Gets or sets an optional local URL to return to when the user cancels.</summary>

        [BindProperty(SupportsGet = true)] 
        public string? ReturnUrl { get; set; }
        
        /// <summary>Gets or sets the student's login username. Display only.</summary>
        public string? UserName { get; set; }
        
        /// <summary>Gets or sets the student's email address. Display only.</summary>
        public string? Email { get; set; }

        
        /// <summary>
        /// Loads the signed-in student's profile, username, email and all available interests,
        /// and pre-fills the form with the student's current values.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The page, or a redirect to the sign-in page if the user or student cannot be found.
        /// </returns>
        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            
            try
            {
                // getting user id
                int userId = User.GetUserId();

                // Getting user auth info based on user id
                User? user = await _userService.ReadByIdAsync(userId, cancellationToken);
                if (user is null)
                {
                    return RedirectToPage("/Account/SignIn");
                }
            
                // Getting username and Email from UserAuthentication object
                UserAuthentication userAuthentication = await _userAuthenticationService.ReadByIdAsync(user.UserAuthenticationId, cancellationToken);
                UserName = userAuthentication?.Username;
                Email = userAuthentication?.Email;
                
                Student? student = await _studentService.ReadByIdAsync(userId, cancellationToken);
                if (student is null)
                {
                    return RedirectToPage("/Account/SignIn");
                }
                
                // Load all interests
                AllInterests = await _interestService.ReadAllAsync(cancellationToken);

                
                // filling in inputmodel
                Input.FirstName = student.FirstName;
                Input.LastName = student.LastName;
                Input.Bio = student.Bio;
                SelectedInterestIds = AllInterests
                    .Where(i => student.Interests.Contains(i.Name))
                    .Select(i => i.Id)
                    .ToList();
                
                InstituteName = student.Institute.Name;
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Noget gik galt ved at opdatere profil, prøv igen senere";
                _logger.LogError(ex, "Couldn't load student");
            }

            return Page();
        }

        /// <summary>
        /// Validates the submitted profile changes and, if valid, updates the student's
        /// first name, last name, bio and interests.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A redirect to the profile page on success; the page with validation errors if the input
        /// is invalid; or a redirect to the sign-in page if the student cannot be found.
        /// </returns>
        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
        {
            try
            {
                int userId = User.GetUserId();
            
                // Loading Student 
                Student? student = await _studentService.ReadByIdAsync(userId, cancellationToken);
                if (student is null)
                {
                    return RedirectToPage("/Account/SignIn");
                }
                
                AllInterests = await _interestService.ReadAllAsync(cancellationToken);
                InstituteName = student.Institute?.Name;
                
                
                // Getting user auth info based on user id
                User? user = await _userService.ReadByIdAsync(userId, cancellationToken);
                if (user is null)
                {
                    return RedirectToPage("/Account/SignIn");
                }
                
                // Load UserName and Email again, if OnPost isnt valid 
                UserAuthentication userAuthentication = await _userAuthenticationService.ReadByIdAsync(user.UserAuthenticationId, cancellationToken);
                UserName = userAuthentication?.Username;
                Email = userAuthentication?.Email;

            
                // Validation if interests are between 1-10
                if (SelectedInterestIds.Count < 1 || SelectedInterestIds.Count > 10)
                {
                    ModelState.AddModelError(nameof(SelectedInterestIds), "Vælg mellem 1 og 10 interesser.");
                }

                // reload page if there's an error with an input
                if (!ModelState.IsValid)
                {
                    return Page();
                }
            
                // Updating Student object before passing it through to repo
                student.FirstName = Input.FirstName.Trim();
                student.LastName = Input.LastName.Trim();
                student.Bio = Input.Bio;
                
                student.Interests = AllInterests
                    .Where(i => SelectedInterestIds.Contains(i.Id))   
                    .Select(i => i.Name)                              
                    .ToList();

                await _studentService.UpdateAsync(userId, student, cancellationToken);

                await UpdateClaimsAsync(student);
                
                TempData["Success"] = "Din profil er opdateret!";
                return RedirectToPage("/Account/Profile/Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Noget gik galt ved at opdatere din profil, prøv igen senere";
                _logger.LogError(ex, "Couldn't update student info");
                return Page();
            }
        }
        /// <summary>
        /// Holds the editable profile fields and their validation rules,
        /// matching the rules used in signup and onboarding.
        /// </summary>
        public class InputModel
        {
            
            [NotWhiteSpace(ErrorMessage = "Fornavn er påkrævet og må ikke kun bestå af mellemrum.")]
            [TrimmedStringLength(2, 63, ErrorMessage = "Fornavn skal være mellem 2 og 63 tegn.")]
            public string FirstName { get; set; } = "";

            [NotWhiteSpace(ErrorMessage = "Efternavn er påkrævet og må ikke kun bestå af mellemrum.")]
            [TrimmedStringLength(2, 63, ErrorMessage = "Efternavn skal være mellem 2 og 63 tegn.")]
            public string LastName { get; set; } = "";

            [StringLength(255, ErrorMessage = "Din bio må højst være 255 tegn.")]
            public string? Bio { get; set; }
        }
        
        /// <summary>
        /// Refreshes the cookie authentication identity after the profile has been updated, so the
        /// <see cref="ClaimTypes.Name"/> claim reflects the student's new name. Role, onboarding status
        /// and profile image claims are carried over from the current cookie, and the cookie's
        /// persistence settings (remember me and expiry) are preserved.
        /// </summary>
        /// <param name="student">The updated <see cref="Student"/> containing the new first and last name.</param>
        /// <returns>A task representing the asynchronous sign-in operation.</returns>
        public async Task UpdateClaimsAsync(Student student)
        {
            // Read the current auth cookie so its settings (remember me + expiry) can be reused
            AuthenticateResult authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            AuthenticationProperties? existingProps = authResult.Properties;

            string fullName = $"{student.FirstName.Trim()} {student.LastName.Trim()}".Trim();

            // Building the new cookie claims with new name, everything else copied from the current cookie
            var updatedClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, student.Id.ToString()),
                new Claim(ClaimTypes.Name, fullName),
                new Claim(ClaimTypes.Role, User.FindFirstValue(ClaimTypes.Role) ?? Role.Student.ToString()),
                new Claim("IsOnboarded", student.IsOnboarded ? "true" : "false"),
                new Claim("ImageId", User.FindFirstValue("ImageId") ?? string.Empty),
                new Claim("ImageFileName", User.FindFirstValue("ImageFileName") ?? string.Empty)
            };

            // Wrap the claims in an identity tied to the cookie authentication scheme
            var updatedIdentity = new ClaimsIdentity(updatedClaims, CookieAuthenticationDefaults.AuthenticationScheme);

            // Keep the same cookie settings as before, so "remember me" users stay logged in
            var updatedProperties = new AuthenticationProperties
            {
                IsPersistent = existingProps?.IsPersistent ?? false,
                ExpiresUtc = existingProps?.ExpiresUtc
            };

            // Signing in again and overwrites the old auth cookie with one containing the updated claims
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(updatedIdentity),
                updatedProperties);
        }
        
    }
}
