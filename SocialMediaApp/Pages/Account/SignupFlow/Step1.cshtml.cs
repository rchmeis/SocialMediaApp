using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaAppLibrary.Validation;
using System.ComponentModel.DataAnnotations;

namespace SocialMediaApp.Pages.Account.SignupFlow
{
    /// <summary>
    /// PageModel for the first step of Student account registration, handling credential input,
    /// institution domain validation, duplicate account checks, password hashing, and session handoff.
    /// </summary>
    public class Step1Model : PageModel
    {
        private readonly IUserAuthenticationService _userAuthenticationService;
        private readonly IInstitutionService _institutionService;
        private readonly ILogger<Step1Model> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="Step1Model"/> class.
        /// </summary>
        /// <param name="userAuthenticationService">Service used for duplicate checks and password hashing.</param>
        /// <param name="institutionService">Service used to retrieve allowed Student email domains.</param>
        /// <param name="logger">Logger used to record diagnostic and error messages during registration.</param>
        public Step1Model(IUserAuthenticationService userAuthenticationService, 
            IInstitutionService institutionService,
            ILogger<Step1Model> logger)
        {
            _userAuthenticationService = userAuthenticationService;
            _institutionService = institutionService;
            _logger = logger;
        }

        /// <summary>
        /// Gets or sets the bound form input data submitted in Step 1.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; } = new();

        /// <summary>
        /// Represents the form fields collected during the first registration step.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            /// Gets or sets the Student's institutional email address.
            /// </summary>
            [Required(ErrorMessage = "Indtast din studiemail")]
            [EmailAddress(ErrorMessage = AccountValidationRules.EmailInvalidMessage)]
            [StringLength(AccountValidationRules.EmailMaxLength,
            ErrorMessage = "E-mailadressen er for lang.")]

            public string Email { get; set; } = string.Empty;


            /// <summary>
            /// Gets or sets the desired account username.
            /// </summary>
            [Required(ErrorMessage = "Vælg et brugernavn")]
            [StringLength(AccountValidationRules.UsernameMaxLength,
            MinimumLength = AccountValidationRules.UsernameMinLength,
            ErrorMessage = AccountValidationRules.UsernameErrorMessage)]
            [RegularExpression(AccountValidationRules.UsernamePattern,
            ErrorMessage = AccountValidationRules.UsernameErrorMessage)]

            public string Username { get; set; } = string.Empty;


            /// <summary>
            /// Gets or sets the chosen plain-text password prior to hashing.
            /// </summary>
            [Required(ErrorMessage = "Vælg en adgangskode.")]
            [DataType(DataType.Password)]
            [StringLength(AccountValidationRules.PasswordMaxLength,
            MinimumLength = AccountValidationRules.PasswordMinLength,
            ErrorMessage = AccountValidationRules.PasswordErrorMessage)]
            [RegularExpression(AccountValidationRules.PasswordPattern,
            ErrorMessage = AccountValidationRules.PasswordErrorMessage)]

            public string Password { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the confirmation password that must match <see cref="Password"/>.
            /// </summary>
            [Required(ErrorMessage ="Feltet 'gentag adgangskode' skal udfyldes")]
            [DataType(DataType.Password)]
            [Compare(nameof(Password), ErrorMessage = "Adgangskode og gentag adgangskode er ikke ens.")]
            public string RepeatPassword { get; set; } = string.Empty;

            [Range(typeof(bool), "true", "true", ErrorMessage = "Du skal acceptere vilkår og privatlivspolitik for at fortsætte.")]
            public bool AcceptTerms { get; set; }
        }

        /// <summary>
        /// Handles HTTP GET requests to display the Step 1 registration form.
        /// </summary>
        public void OnGet()
        {
        }

        /// <summary>
        /// Handles HTTP POST requests for Step 1 registration by validating inputs, checking
        /// allowed Student email domains and existing accounts, hashing the password, storing the
        /// pending <see cref="UserAuthentication"/> in session, and redirecting to Step 2.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A redirect to <c>/Account/SignupFlow/Step2</c> when validation succeeds, or the current
        /// page with <see cref="PageModel.ModelState"/> errors if any check fails.
        /// </returns>
        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken=default)
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // explicit check with custom errormessages using helper methods
            if (!AccountValidationRules.IsValidUsername(Input.Username))
            {
                ModelState.AddModelError(
                    $"{nameof(Input)}.{nameof(Input.Username)}",
                    AccountValidationRules.UsernameErrorMessage);
            }

            if (!AccountValidationRules.IsValidPassword(Input.Password))
            {
                ModelState.AddModelError(
                    $"{nameof(Input)}.{nameof(Input.Password)}",
                    AccountValidationRules.PasswordErrorMessage);
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            
            List<string> allowedDomains = new List<string>();
            try
            {
                allowedDomains = await _institutionService.ReadAllDomainsAsync(cancellationToken);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Failed to load allowed Student domains during Step 1 registration.");
                ModelState.AddModelError(
                    string.Empty,
                    "Kunne ikke bekræfte din studiemail lige nu. Prøv igen eller kontakt systemadministratoren.");
                return Page();
            }

            // Normalize inputs before saving/passing along
            string normalizedEmail = Input.Email.Trim().ToLowerInvariant();
            string normalizedUsername = Input.Username.Trim();

            if (!AccountValidationRules.HasAllowedStudentDomain(normalizedEmail, allowedDomains))
            {
                ModelState.AddModelError(
                    $"{nameof(Input)}.{nameof(Input.Email)}",
                    AccountValidationRules.StudentEmailDomainErrorMessage);
                return Page();
            }


            DuplicateAccountCheck duplicates;
            try
            {
                duplicates = await _userAuthenticationService.CheckDuplicateAccountAsync(normalizedEmail,
                    normalizedUsername, cancellationToken);
            }
            catch(Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to check duplicate account for email {Email} or username {Username} during Step 1.",
                    normalizedEmail,
                    normalizedUsername);
                ModelState.AddModelError(
                    string.Empty,
                    "Kunne ikke kontrollere om kontoen allerede findes. Prøv igen eller kontakt systemadministratoren.");
                return Page();
            }
            

            if (duplicates.EmailExists)
            {
                ModelState.AddModelError(
                    $"{nameof(Input)}.{nameof(Input.Email)}",
                    "Denne e-mailadresse er allerede i brug.");
            }

            if (duplicates.UsernameExists)
            {
                ModelState.AddModelError(
                    $"{nameof(Input)}.{nameof(Input.Username)}",
                    "Dette brugernavn er allerede optaget.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }


            UserAuthentication userAuth = new UserAuthentication
            {
                Email = normalizedEmail,
                Username = normalizedUsername,
                Role = Role.Student,
                IsVerified = false
            };
            try
            {
                userAuth.PasswordHashed = _userAuthenticationService.HashPassword(userAuth, Input.Password);
            }
            catch(Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to hash password for email {Email} during Step 1 registration.",
                    normalizedEmail);
                ModelState.AddModelError(
                    string.Empty,
                    "Der opstod en fejl under klargøring af din adgangskode. Prøv igen.");
                return Page();
            }

            try
            {
                HttpContext.Session.SetUserAuthentication(userAuth);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to store pending UserAuthentication in session for email {Email} during Step 1.",
                    normalizedEmail);
                ModelState.AddModelError(
                    string.Empty,
                    "Kunne ikke gemme dine tilmeldingsoplysninger midlertidigt. Prøv igen.");
                return Page();
            }

            TempData["success"] = "Indtast verificeringskode og bekræft for at oprette din bruger - forlad ikke siden!";

            return RedirectToPage("/Account/SignupFlow/Step2");
        }
    }
}
