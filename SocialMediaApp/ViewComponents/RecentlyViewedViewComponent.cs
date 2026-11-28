using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Security.Claims;
using System.Text.Json;

namespace SocialMediaApp.ViewComponents
{
    /// <summary>
    /// ViewComponent der henter den indloggede brugers senest besøgte profiler fra en bruger-specifik cookie
    /// og sender dem videre til komponentens Razor-view.
    /// </summary>
    public class RecentlyViewedViewComponent : ViewComponent
    {
        private const int MaxRecentProfiles = 5;
        private readonly IUserService _userService;

        /// <summary>
        /// Initialiserer en ny instans af <see cref="RecentlyViewedViewComponent"/>.
        /// </summary>
        /// <param name="userService">Service til opslag af brugeroversigter ud fra bruger-ID'er.</param>
        public RecentlyViewedViewComponent(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Eksekverer komponenten asynkront ved at læse brugerens cookie med senest sete profil-ID'er,
        /// hente de tilhørende <see cref="UserSummary"/>-objekter i samme rækkefølge og returnere viewet.
        /// </summary>
        /// <param name="cancellationToken">Token til annullering af asynkrone kald til servicelaget.</param>
        /// <returns>
        /// Et <see cref="IViewComponentResult"/> med en sorteret liste af <see cref="UserSummary"/>-objekter
        /// (eller en tom liste, hvis brugeren ikke er autentificeret, mangler cookie eller ikke har nogen gemte profiler).
        /// </returns>
        public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken = default)
        {
            if (User?.Identity?.IsAuthenticated != true)
            {
                return View(new List<UserSummary>());
            }
            int loggedInUserId;
            try
            {
                loggedInUserId = ClaimsPrincipalExtensions.GetUserId(HttpContext.User);
            }
            catch (UnauthorizedAccessException)
            {
                return View(new List<UserSummary>());
            }

            string cookieName = $"recent_profiles_{loggedInUserId}";
            if (!HttpContext.Request.Cookies.TryGetValue(cookieName, out string? existingJson) ||
                string.IsNullOrWhiteSpace(existingJson))
            {
                return View(new List<UserSummary>());
            }

            List<int> recentIds;
            try
            {
                recentIds = JsonSerializer.Deserialize<List<int>>(existingJson) ?? new List<int>();
            }
            catch (JsonException)
            {
                return View(new List<UserSummary>());
            }

            recentIds = recentIds
                .Distinct()
                .Take(MaxRecentProfiles)
                .ToList();

            if (recentIds.Count == 0)
            {
                return View(new List<UserSummary>());
            }
            
            List<UserSummary> summaries = await _userService.GetSummariesByIdsAsync(recentIds, cancellationToken);
            Dictionary<int, UserSummary> byId = summaries.ToDictionary(u => u.Id);

            List<UserSummary> orderedSummaries = recentIds //looks up UserSummaries using the ordered list from the cookie and a dictionary for key-based-lookup
                .Where(id => byId.ContainsKey(id))   //filters out any ID from the cookie that wasn't returned in summaries (for example, if that user account was deleted).
                .Select(id => byId[id])
                .ToList();

            return View(orderedSummaries);
            }
        }

        //NOTE____________
        //When InvokeAsync calls return View(orderedSummaries); without specifying a view name, ASP.NET Core defaults the view name to Default and searches these convention paths in order:

        ///Pages/Components/RecentlyViewed/Default.cshtml
        ///Pages/Shared/Components/RecentlyViewed/Default.cshtml
        ///Views/Shared/Components/RecentlyViewed/Default.cshtml
    }
}