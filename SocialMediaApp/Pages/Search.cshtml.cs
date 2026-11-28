using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Security.Claims;
using System.Text.Json;

namespace SocialMediaApp.Pages
{
    /// <summary>
    /// Handles profile search queries and actions for managing recently viewed profile cookies.
    /// </summary>
    public class SearchModel : PageModel
    {
        /// <summary>
        /// Handles HTTP GET requests for the search page.
        /// </summary>
        private const int _maxRecentProfiles = 5;
        private const int _pageSize = 20;
        private readonly IUserService _userService;

        /// <summary>
        /// Initializes a new instance of the <see cref="SearchModel"/> class.
        /// </summary>
        /// <param name="userService">The user service used to search user profiles.</param>
        public SearchModel(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Gets or sets the paginated search results containing matching <see cref="UserSummary"/> items.
        /// </summary>
        public GenericPaginatedResult<UserSummary> Results { get; set; }

        /// <summary>
        /// Gets or sets the current page number bound from the <c>page</c> query parameter.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        [FromQuery(Name = "page")]
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets the search query bound from the <c>q</c> query parameter.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        [FromQuery(Name = "q")]
        public string? Q { get; set; }

        /// <summary>
        /// Handles HTTP GET requests for the search page and executes a paginated user search.
        /// </summary>
        /// <param name="cancellationToken">A token to cancel the asynchronous search operation.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task OnGetAsync(CancellationToken cancellationToken = default)
        {            
            PaginationOptions options = new PaginationOptions
            {
                PageNumber = PageNumber < 1 ? 1 : PageNumber,
                PageSize = _pageSize
            };

            Results = await _userService.SearchUsersAsync(
                options,
                Q ?? string.Empty,
                cancellationToken);
        }

        /// <summary>
        /// Removes a specific profile identifier from the signed-in user's recently viewed cookie
        /// and redirects back to the originating local page.
        /// </summary>
        /// <param name="profileId">The identifier of the profile to remove from the recent list.</param>
        /// <param name="returnUrl">An optional local URL to redirect to after updating the cookie.</param>
        /// <returns>A local redirect to <paramref name="returnUrl"/> if valid; otherwise, a redirect to <c>/Index</c>.</returns>
        public IActionResult OnPostRemoveRecent(int profileId, string? returnUrl = null)
        {
            try
            {
                int loggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);
                string cookieName = $"recent_profiles_{loggedInUserId}";
                List<int> recentIds = ReadRecentProfileIds(cookieName);

                recentIds.RemoveAll(id => id == profileId);
                recentIds = recentIds.Distinct().Take(_maxRecentProfiles).ToList();

                if (recentIds.Count == 0)
                {
                    Response.Cookies.Delete(cookieName);
                }
                else
                {
                    WriteRecentProfileIds(cookieName, recentIds);
                }
                return RedirectToSafeLocalUrl(returnUrl);
            }
            catch(UnauthorizedAccessException ex)
            {
                return RedirectToPage("/Account/SignIn");
            }
        }

        /// <summary>
        /// Deletes the recently viewed profile cookie for the signed-in user
        /// and redirects back to the originating local page.
        /// </summary>
        /// <param name="returnUrl">An optional local URL to redirect to after clearing the cookie.</param>
        /// <returns>A local redirect to <paramref name="returnUrl"/> if valid; otherwise, a redirect to <c>/Index</c>.</returns>
        public IActionResult OnPostClearRecent(string? returnUrl = null)
        {
            try
            {
                int loggedInUserId = ClaimsPrincipalExtensions.GetUserId(User);

                string cookieName = $"recent_profiles_{loggedInUserId}";
                Response.Cookies.Delete(cookieName);

                return RedirectToSafeLocalUrl(returnUrl);
            }
            catch (UnauthorizedAccessException ex)
            {
                return RedirectToPage("/Account/SignIn");
            }
        }


        /// <summary>
        /// Reads and deserializes a list of recently viewed profile identifiers from a cookie.
        /// </summary>
        /// <param name="cookieName">The name of the cookie containing serialized profile identifiers.</param>
        /// <returns>The deserialized list of profile identifiers, or an empty list if missing or invalid JSON.</returns>
        private List<int> ReadRecentProfileIds(string cookieName)
        {
            if (!Request.Cookies.TryGetValue(cookieName, out string? existingJson) ||
                string.IsNullOrWhiteSpace(existingJson))
            {
                return new List<int>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<int>>(existingJson) ?? new List<int>();
            }
            catch (JsonException)
            {
                return new List<int>();
            }
        }

        /// <summary>
        /// Serializes and writes the list of recently viewed profile identifiers to a cookie.
        /// </summary>
        /// <param name="cookieName">The name of the target cookie.</param>
        /// <param name="ids">The ordered list of profile identifiers to persist.</param>
        private void WriteRecentProfileIds(string cookieName, List<int> ids)
        {
            string json = JsonSerializer.Serialize(ids);

            CookieOptions options = new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddDays(30)
            };

            Response.Cookies.Append(cookieName, json, options);
        }

        /// <summary>
        /// Redirects to <paramref name="returnUrl"/> when it is a safe local URL; otherwise, redirects to <c>/Index</c>.
        /// </summary>
        /// <param name="returnUrl">The candidate return URL to validate.</param>
        /// <returns>A local redirect result to <paramref name="returnUrl"/> or a page redirect to <c>/Index</c>.</returns>
        private IActionResult RedirectToSafeLocalUrl(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToPage("/Index");
        }
    }
}