using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaApp.Pages
{
    public class FeedModel : PageModel
    {
        private readonly IPostService _postService;
        private readonly ILikeService _likeService;

        [BindProperty]
        public string ReturnUrl { get; set; }
        /// <summary>
        /// Gets or sets the paginated result of posts to be displayed in the feed.
        /// </summary>
        public GenericPaginatedResult<Post> Posts { get; set; } = new GenericPaginatedResult<Post>();

        /// <summary>
        /// Gets or sets the filter options for the feed, allowing users to filter posts based on specific criteria. This property is bound to the query string parameters and supports GET requests.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        public FilterOptions FilterOptions { get; set; } = new FilterOptions();

        /// <summary>
        /// Gets or sets a collection of post IDs that the current user has liked. This is used to determine which posts should be displayed as liked in the feed.
        /// </summary>
        public HashSet<int> LikedPostIds { get; set; } = new HashSet<int>();

        /// <summary>
        /// Gets a message to be displayed when there are no posts available in the current feed tab. The message varies based on the selected tab.
        /// </summary>
        public string EmptyMessage
        {
            get
            {
                if (!Enum.TryParse(CurrentTab, true, out FeedTab tab))
                {
                    tab = default;
                }

                switch (tab)
                {
                    case FeedTab.Recommended:
                        return "Der er ingen anbefalede opslag at vise.";
                    case FeedTab.Following:
                        return "Du følger ingen brugere, eller de har ikke lavet opslag endnu.";
                    case FeedTab.Newest:
                        return "Der er ingen nye opslag at vise.";
                    default:
                        return "Der er ingen opslag at vise.";
                }
            }
        }

        /// <summary>
        /// Gets or sets the current page number for pagination. This property is bound to the query string parameter "page" and defaults to 1 if not specified.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        [FromQuery(Name = "page")]
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets a dictionary that maps each feed tab to its corresponding display name. This is used to render the tab navigation in the feed page.
        /// </summary>
        public Dictionary<FeedTab, string> FeedTabs { get; set; } = new Dictionary<FeedTab, string>
        {
            { FeedTab.Recommended, "For dig" },
            { FeedTab.Following, "Følger" },
            { FeedTab.Newest, "Nyeste" }
        };

        /// <summary>
        /// Gets or sets the current feed tab selected by the user. This property is bound to the query string parameter "tab" and defaults to an empty string if not specified.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        [FromQuery(Name = "tab")]
        public string CurrentTab { get; set; } = string.Empty;

        public FeedModel(IPostService postService, ILikeService likeService)
        {
            _postService = postService;
            _likeService = likeService;
        }

        public async Task<IActionResult> OnGetAsync(string? tab, [FromQuery] FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            Enum.TryParse(tab, ignoreCase: true, out FeedTab currentTab);
            CurrentTab = currentTab.ToString().ToLower();

            // If the tab is not valid, redirect to the recommended tab
            if (!IsValidUrl(tab, PageNumber))
            {
                return RedirectToPage("/Feed", new { tab = FeedTab.Recommended.ToString().ToLower(), page = 1 });
            }

            PaginationOptions paginationOptions = new PaginationOptions
            { 
                PageNumber = PageNumber,
                PageSize = 20
            };

            FilterOptions = filterOptions ?? new FilterOptions();

            switch (currentTab)
            {
                case FeedTab.Recommended:
                    Posts = await _postService.GetRecommendedFeedAsync(ClaimsPrincipalExtensions.GetUserId(User), paginationOptions, FilterOptions, cancellationToken);
                    break;
                case FeedTab.Following:
                    Posts = await _postService.GetFollowingFeedAsync(ClaimsPrincipalExtensions.GetUserId(User), paginationOptions, FilterOptions, cancellationToken);
                    break;
                case FeedTab.Newest:
                    Posts = await _postService.GetNewestFeedAsync(paginationOptions, FilterOptions, cancellationToken);
                    break;
                default:
                    return RedirectToPage("/Feed", new { tab = FeedTab.Recommended.ToString().ToLower(), page = 1 });
            }

            int userId = ClaimsPrincipalExtensions.GetUserId(User);

            // To determine which posts are liked by the user, we need to check each post in the current page and assign the liked post IDs to the LikedPostIds HashSet
            foreach (Post post in Posts.Items)
            {
                bool isLiked = await _likeService.IsLikedAsync(new PostLike(userId, post.Id), cancellationToken);

                if (isLiked)
                {
                    LikedPostIds.Add(post.Id);
                }
            }

            return Page();
        }

        public async Task<IActionResult> OnPostLikeAsync(int postId, string tab, int pageNumber, CancellationToken cancellationToken)
        {
            Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);

            if (post == null)
            {
                return NotFound();
            }

            int userId = ClaimsPrincipalExtensions.GetUserId(User);

            PostLike key = new PostLike(userId, postId);

            try
            {
                await _likeService.LikeAsync(key, cancellationToken);
            }
            catch(Exception)
            {
                TempData["Error"] = "Hov - du har allerede liket dette opslag. Prøv at opfriske siden";
            }

            if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }
            return Redirect($"{Url.Page("/Feed", new { tab, page = pageNumber })}#post-{postId}");
        }

        public async Task<IActionResult> OnPostUnlikeAsync(int postId, string tab, int pageNumber, CancellationToken cancellationToken)
        {
            Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);

            if (post == null)
            {
                return NotFound();
            }

            int userId = ClaimsPrincipalExtensions.GetUserId(User);

            PostLike key = new PostLike(userId, postId);

            try                                                            
            {                                                              
                await _likeService.UnlikeAsync(key, cancellationToken);
            }                                                              
            catch (Exception)                                              
            {                                                              
                TempData["Error"] = "Noget gik galt, prøv igen.";          
            }        

            if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }

            return Redirect($"{Url.Page("/Feed", new { tab, page = pageNumber })}#post-{postId}");
        }

        /// <summary>
        /// Generates the URL for a specific page in the feed, preserving the current tab.
        /// </summary>
        /// <param name="page">The page number to generate the URL for.</param>
        /// <returns>The URL for the specified page.</returns>
        public string GetPageUrl(int page)
        {
            string url = Url.Page("/Feed", new { tab = CurrentTab.ToString().ToLower() })!;

            return QueryHelpers.AddQueryString(url, "page", page.ToString());
        }

        /// <summary>
        /// Validates the tab and page number parameters from the URL.
        /// </summary>
        /// <param name="tab">The tab parameter from the URL.</param>
        /// <param name="pageNumber">The page number parameter from the URL.</param>
        /// <returns>True if the parameters are valid; otherwise, false.</returns>
        private bool IsValidUrl(string? tab, int? pageNumber)
        {
            if (string.IsNullOrEmpty(tab) || !Enum.TryParse(tab, ignoreCase: true, out FeedTab _))
            {
                return false;
            }

            if (pageNumber == null || pageNumber < 1)
            {
                return false;
            }

            return true;
        }
    }
}
