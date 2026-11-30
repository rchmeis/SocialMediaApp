using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Security.Claims;

namespace SocialMediaApp.Pages.Account.Inbox
{
    public class IndexModel : PageModel
    {
        private readonly IMessageService _messageService;
        private readonly IUserService _userService;
        private readonly ILogger<IndexModel> _logger;
        private const int _pagesize = 15;

        public IndexModel(IMessageService messageService, IUserService userService, ILogger<IndexModel> logger)
        {
            _messageService = messageService;
            _userService = userService;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)]
        public int PageNumber { get; set; } = 1;        
        public UserSummary? LoggedInUser { get; set; }
        public GenericPaginatedResult<ConversationViewModel> ConversationsPage { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            try
            {
                int loggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
                LoggedInUser = await _userService.GetSummaryByIdAsync(loggedInUserId, cancellationToken);

                int validPageNumber = PageNumber < 1 ? 1 : PageNumber;
                PaginationOptions pagination = new PaginationOptions { PageNumber = validPageNumber, PageSize = _pagesize };
                ConversationsPage = await _messageService.GetConversationsAsync(loggedInUserId, pagination, cancellationToken);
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
                int loggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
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
