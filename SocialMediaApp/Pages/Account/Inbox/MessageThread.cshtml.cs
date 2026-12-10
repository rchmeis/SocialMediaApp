
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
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
        /// <param name="logger">Logger used to record warnings and errors.</param>
        public MessageThreadModel(IMessageService messageService, ILogger<PrivateMessage> logger)
        {
            _messageService = messageService;
            _logger = logger;
        }

        /// <summary>
        /// Gets or sets the ID of the authenticated user.
        /// </summary>
        public int LoggedInId { get; set; }

        /// <summary>
        /// Gets or sets the name of the conversation partner.
        /// </summary>
        public string PartnerName { get; set; } = "Beskedtråd";

        /// <summary>
        /// Gets or sets the avatar URL of the conversation partner, or <see langword="null"/> if unavailable.
        /// </summary>
        public string? PartnerAvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the messages for the current page ordered chronologically from oldest to newest.
        /// </summary>
        public List<MessageThreadViewModel> OrderedMessages { get; set; } = new();

        /// <summary>
        /// Gets or sets the text content of the new message submitted via the thread form.
        /// </summary>
        [BindProperty]
        public string NewMessageContent { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the paginated list of <see cref="MessageThreadViewModel"/> items for the active conversation.
        /// </summary>
        public GenericPaginatedResult<MessageThreadViewModel> Results { get; set; } = new();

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
            int validPageNumber = PageNumber < 1 ? 1 : PageNumber;
            try
            {
                LoggedInId = User.GetUserId();

                Results = await _messageService.GetListByIdAsync(
                    LoggedInId, TargetId, 
                    new PaginationOptions { PageNumber = validPageNumber, PageSize = _pagesize }, 
                    cancellationToken);

                OrderedMessages = Results.Items != null
                        ? Results.Items.AsEnumerable().Reverse().ToList()
                        : new List<MessageThreadViewModel>();

                var partnerMessage = OrderedMessages.FirstOrDefault(m =>
                    m.SenderId == TargetId || m.ReceiverId == TargetId);

                if (partnerMessage != null)
                {
                    if (partnerMessage.SenderId == TargetId)
                    {
                        PartnerName = partnerMessage.SenderDisplayName;
                        PartnerAvatarUrl = partnerMessage.SenderAvatarUrl;
                    }
                    else
                    {
                        PartnerName = partnerMessage.ReceiverDisplayName;
                        PartnerAvatarUrl = partnerMessage.ReceiverAvatarUrl;
                    }
                }


                //logic to mark messages "read". 
                List<int> unreadMessageIds = Results.Items
                    .Where(i => i.ReceiverId == LoggedInId && i.ReadAt == null)
                    .Select(i => i.MessageId)
                    .Distinct()
                    .ToList(); 

                if(unreadMessageIds.Count>0)
                {
                    await _messageService.MessagesReadAsync(unreadMessageIds, cancellationToken);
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
            catch (Exception ex)
            {
                var nameIdentifierValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _logger.LogError(
                    ex,
                    "An error occurred while loading private messages for user {UserClaim} with target {TargetId} on page {PageNumber}",
                    nameIdentifierValue ?? "<null>",
                    TargetId,
                    validPageNumber);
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
            int validPageNumber = PageNumber < 1 ? 1 : PageNumber;

            if (TargetId <= 0 || string.IsNullOrWhiteSpace(NewMessageContent))
            {
                return RedirectToPage(new { targetId = TargetId, pageNumber = validPageNumber });
            }

            try
            {
                LoggedInId = User.GetUserId();               

                if (TargetId == LoggedInId)
                {
                    TempData["Error"] = "Du kan ikke sende en besked til dig selv";
                    return RedirectToPage("/Account/Inbox/Index");
                }

                Results = await _messageService.GetListByIdAsync(
                    LoggedInId, TargetId,
                    new PaginationOptions { PageNumber = validPageNumber, PageSize = _pagesize },
                    cancellationToken);

                 bool isOtherUserDeleted = Results.Items.Any(i =>
                        (i.ReceiverId != LoggedInId && i.IsReceiverDeleted) ||
                        (i.SenderId != LoggedInId && i.IsSenderDeleted));

                if (isOtherUserDeleted)
                {
                    TempData["Error"] = "Brugeren er slettet og kan derfor ikke modtage beskeder";
                    return RedirectToPage("/Account/Inbox/MessageThread");
                }

                //check if the user has sent less messages than 10 in a minute
                if (!await _messageService.CanSendMessageAsync(LoggedInId))
                {
                    TempData["Error"] = "Du sender beskeder for hurtigt. Vent lidt.";
                    return RedirectToPage(new { targetId = TargetId, pageNumber = validPageNumber });
                }


                bool sent = await _messageService.SendMessageAsync(LoggedInId, TargetId, NewMessageContent.Trim(), cancellationToken);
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
                    "An error occurred while sending a private message from user {UserClaim} to target {TargetId} on page {PageNumber}",
                    nameIdentifierValue ?? "<null>",
                    TargetId,
                    validPageNumber);
                TempData["Error"] = "Der opstod en systemfejl ved afsendelse af besked. Prøv igen eller kontakt systemadministrator";
                return RedirectToPage("/Account/Inbox/MessageThread", new { targetId = TargetId, pageNumber = validPageNumber });
            }
        }
    }
}
