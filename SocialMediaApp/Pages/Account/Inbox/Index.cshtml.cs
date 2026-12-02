using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Security.Claims;
using static Org.BouncyCastle.Crypto.Engines.SM2Engine;

namespace SocialMediaApp.Pages.Account.Inbox
{
    /// <summary>
    /// PageModel for viewing the authenticated user's paginated private message inbox.
    /// </summary>
    public class IndexModel : PageModel
    {
        private readonly IMessageService _messageService;
        private readonly IUserService _userService;
        private readonly ILogger<IndexModel> _logger;
        private const int _pagesize = 15;

        /// <summary>
        /// Initializes a new instance of the <see cref="IndexModel"/> class.
        /// </summary>
        /// <param name="messageService">Service used to retrieve paginated conversations.</param>
        /// <param name="userService">Service used to retrieve summary information for the logged-in user.</param>
        /// <param name="logger">Logger used to record authentication warnings and unexpected errors.</param>
        public IndexModel(IMessageService messageService, IUserService userService, ILogger<IndexModel> logger)
        {
            _messageService = messageService;
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Gets or sets the current 1-based page number for loading conversations.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets the profile summary of the currently authenticated user.
        /// </summary>
        public UserSummary? LoggedInUser { get; set; }

        /// <summary>
        /// Gets or sets the paginated collection of conversations for the logged-in user.
        /// </summary>
        public GenericPaginatedResult<ConversationViewModel> ConversationsPage { get; set; } = new();

        /// <summary>
        /// Gets or sets the total number of pages available in <see cref="ConversationsPage"/>.
        /// </summary>
        public int TotalPages { get; set; } = 1;

        /// <summary>
        /// Handles <c>GET</c> requests to load the logged-in user's profile summary and paginated conversation list.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the asynchronous request.</param>
        /// <returns>
        /// The rendered inbox page, or a redirect to <c>/Account/SignIn</c> or <c>/Account/Profile/Index</c> on error.
        /// </returns>
        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            try
            {
                int loggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
                LoggedInUser = await _userService.GetSummaryByIdAsync(loggedInUserId, cancellationToken);

                int validPageNumber = PageNumber < 1 ? 1 : PageNumber;
                PaginationOptions pagination = new PaginationOptions { PageNumber = validPageNumber, PageSize = _pagesize };
                ConversationsPage = await _messageService.GetConversationsAsync(loggedInUserId, pagination, cancellationToken);
                
                TotalPages= ConversationsPage.PageSize > 0
                           ? (int)Math.Ceiling((double)ConversationsPage.TotalCount / ConversationsPage.PageSize)
                           : 0;
                return Page();
            }
            catch (UnauthorizedAccessException ex)
            {
                var nameIdentifierValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _logger.LogWarning(
                    ex,
                    "Failed to extract valid {ClaimType} from current user. Raw value: {ClaimValue}",
                    ClaimTypes.NameIdentifier,
                    nameIdentifierValue ?? "<null>");

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "Hov - der er opstået en fejl i dit brugerlogin. Log ind igen og kontakt systemadministrator hvis problemet vedbliver.";

                return RedirectToPage("/Account/SignIn");
            }
            catch(Exception ex)
            {
                var loggedInUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _logger.LogError(
                    ex, 
                    "An error occured while loading the conversations for user {loggedInUserId} and page {PageNumber}",
                    loggedInUserId,PageNumber);
                TempData["Error"] = "Der opstod en fejl under læsning af din indbakke - prøv igen eller kontakt systemadministrator";
                return RedirectToPage("/Account/Profile/Index");
            }
            
        }
    }
}
