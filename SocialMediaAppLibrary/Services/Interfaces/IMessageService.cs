using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IMessageService:ICrud<PrivateMessage, int>
    {
        public Task<GenericPaginatedResult<PrivateMessage>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken);
        public Task<bool> SendMessageAsync(int targetId, int loggedInId, string content, CancellationToken cancellation)

        /// <summary>
        /// Retrieves a paginated list of active private message conversations for the specified user,
        /// ordered by the most recent message in each conversation.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the currently logged-in user.</param>
        /// <param name="pagination">The pagination options specifying the page number and page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing <see cref="ConversationViewModel"/> items
        /// for the requested page, along with total conversation count and pagination metadata.
        /// </returns>
        Task<GenericPaginatedResult<ConversationViewModel>> GetConversationsAsync(
            int loggedInUserId,
            PaginationOptions pagination,
            CancellationToken cancellationToken = default);
    }
}
