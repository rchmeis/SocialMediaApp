using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Org.BouncyCastle.Tls.Crypto;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Security.Claims;

namespace SocialMediaApp.Pages.Account.Inbox
{
    /// <summary>
    /// PageModel for viewing paginated private messages with a specific user and sending new messages in the thread.
    /// </summary>
    public class MessageThreadModel : PageModel
    {
        private readonly IMessageService _messageService;
        private readonly int _pagesize = 10;
        private readonly ILogger<PrivateMessage> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageThreadModel"/> class.
        /// </summary>
        /// <param name="messageService">Service used to query and send private messages.</param>
        public MessageThreadModel(IMessageService messageService, ILogger<PrivateMessage> logger)
        {
            _messageService = messageService;
            _logger = logger;
        }

        /// <summary>
        /// Gets or sets the text content of the new message submitted via the thread form.
        /// </summary>
        [BindProperty]
        public string NewMessageContent { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the paginated list of <see cref="PrivateMessage"/> items for the active conversation.
        /// </summary>
        public GenericPaginatedResult<PrivateMessage> Results { get; set; }

        /// <summary>
        /// Gets or sets the current 1-based page number for loading message history.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets the user ID of the conversation partner.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        public int TargetId { get; set; }

        /// <summary>
        /// Handles <c>GET</c> requests to load a paginated page of messages with <see cref="TargetId"/>.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the asynchronous request.</param>
        /// <returns>
        /// The rendered thread page, or a redirect to <c>/Feed</c> or <c>/Account/SignIn</c> on invalid input or missing user ID.
        /// </returns>
        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            if (TargetId <= 0)
            {
                TempData["Error"] = "Brugeren du forsøgte at sende en besked til, findes ikke";
                return RedirectToPage("/Feed");
            }

            try
            {
                int loggedInId = ClaimsPrincipalExtensions.GetUserId(User);
                Results = await _messageService.GetListByIdAsync(
                    loggedInId, TargetId, 
                    new PaginationOptions { PageNumber = PageNumber, PageSize = _pagesize }, 
                    cancellationToken);

                List<int> privateMessageIds = Results?.Items?
                    .Where(i => i.Receiver?.Id == loggedInId && i.ReadAt == null)
                    .Select(i => i.Id)
                    .Distinct()
                    .ToList() ?? []; 

                if(privateMessageIds.Count>0)
                {
                    await _messageService.MessagesReadAsync(privateMessageIds, cancellationToken);
                }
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
                TempData["Error"] = "systemfejl - din profil mangler id. Kontakt systemadministrator";
                return RedirectToPage("/Account/SignIn");
            }
            catch(Exception ex)
            {
                var nameIdentifierValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _logger.LogError(
                    ex,
                    "An error occured while loading the private messages for user {loggedInId} and page {PageNumber}",
                    nameIdentifierValue, PageNumber);
                TempData["Error"] = "Der opstod en fejl under læsning af beskeder fra databasen. Prøv igen og kontakt systemadministrator, hvis problemer vedbliver.";
                return RedirectToPage("/Account/Profile/Index");
            }
        }

        /// <summary>
        /// Handles <c>POST</c> requests for the <c>SendMessage</c> handler to persist a new message to <see cref="TargetId"/>.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the asynchronous request.</param>
        /// <returns>
        /// A redirect back to the thread (on page 1 when sent so the newest message is visible), or <c>/Account/SignIn</c> if the user ID claim is missing.
        /// </returns>
        public async Task<IActionResult> OnPostSendMessageAsync(CancellationToken cancellationToken)
        {
            if (TargetId <= 0 || string.IsNullOrWhiteSpace(NewMessageContent))
            {
                return RedirectToPage(new { targetId = TargetId, pageNumber = PageNumber });
            }

            try
            {
                int loggedInId = ClaimsPrincipalExtensions.GetUserId(User);

                bool sent = await _messageService.SendMessageAsync(loggedInId, TargetId, NewMessageContent.Trim(), cancellationToken);
                if (!sent)
                {
                    TempData["Error"] = "Der opstod en fejl ved afsendelse af beskeden. Prøv igen og kontakt en systemadmin hvis problemet fortsætter";
                }

                return RedirectToPage(new { targetId = TargetId, pageNumber = 1 });
            }
            catch (UnauthorizedAccessException ex)
            {
                var nameIdentifierValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _logger.LogWarning(
                    ex,
                    "Failed to extract valid {ClaimType} from current user. Raw value: {ClaimValue}",
                    ClaimTypes.NameIdentifier,
                    nameIdentifierValue ?? "<null>");
                TempData["Error"] = "systemfejl - din profil mangler id. Kontakt systemadministrator";
                return RedirectToPage("/Account/SignIn");
            }
            catch (Exception ex)
            {
                var nameIdentifierValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _logger.LogError(
                    ex,
                    "An error occured while loading the private messages for user {loggedInId} and page {PageNumber}",
                    nameIdentifierValue, PageNumber);
                TempData["Error"] = "Der opstod en systemfejl ved afsendelse af besked. Prøv igen eller kontakt systemadministrator";
                return RedirectToPage("/Account/Inbox/MessageThread", new { targetId = TargetId, pageNumber = PageNumber });
            }
        }
    }
}
