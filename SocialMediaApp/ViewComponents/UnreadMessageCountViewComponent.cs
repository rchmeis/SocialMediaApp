using Microsoft.AspNetCore.Mvc;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaApp.ViewComponents
{
    /// <summary>
    /// Renders the total unread private message count badge for the currently signed-in user.
    /// </summary>
    public class UnreadMessageCountViewComponent: ViewComponent
    {
        private readonly IMessageService _messageService;

        /// <summary>
        /// Initializes a new instance of the <see cref="UnreadMessageCountViewComponent"/> class.
        /// </summary>
        /// <param name="messageService">The service used to retrieve unread private message counts.</param>
        public UnreadMessageCountViewComponent(IMessageService messageService)
        {
            _messageService = messageService;
        }

        /// <summary>
        /// Invokes the view component asynchronously to fetch the unread message count and render the badge view.
        /// </summary>
        /// <param name="variant">The display variant passed to the view, such as <c>"avatar"</c> or <c>"inbox"</c>.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
        /// <returns>
        /// A view component result containing the unread message count, or <c>0</c> if the user is unauthorized or an error occurs.
        /// </returns>
        public async Task<IViewComponentResult> InvokeAsync(
            string variant="avatar",
            CancellationToken cancellationToken=default)
        {
            ViewData["Variant"] = variant;  //passes the variant string (avatar or inbox) from our ViewComponent C# code into our Components/UnreadMessageCount/Default.cshtml Razor View.

            try
            {
                int loggedInUserId=ClaimsPrincipalExtensions.GetUserId(HttpContext.User);
                int totalCount = await _messageService.GetUnreadCountAsync(loggedInUserId, cancellationToken);
                return View(Math.Max(0, totalCount));
            }
            catch(UnauthorizedAccessException ex)
            {
                return View(0);
            }
            catch(Exception ex)
            {
                return View(0);
            }
        }
    }
}
