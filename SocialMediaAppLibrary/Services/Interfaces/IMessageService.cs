using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    /// <summary>
    /// Defines business operations for retrieving conversations, sending private messages, and marking messages as read.
    /// </summary>
    public interface IMessageService
    {
        public Task<PrivateMessage> DeleteAsync(int id, CancellationToken cancellationToken);
      

        /// <summary>
        /// Retrieves a paginated list of private messages exchanged between the logged-in user and a target user.
        /// </summary>
        /// <param name="loggedInId">The unique identifier of the currently logged-in user.</param>
        /// <param name="targetId">The unique identifier of the conversation partner.</param>
        /// <param name="options">Pagination options specifying the desired page number and page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation of the asynchronous operation.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing <see cref="MessageThreadViewModel"/> items for the requested page,
        /// along with total message count and pagination status.
        /// </returns>
        public Task<GenericPaginatedResult<MessageThreadViewModel>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken);

        /// <summary>
        /// Sends a new private message from the logged-in user to a target user.
        /// </summary>
        /// <param name="targetId">The unique identifier of the receiving user.</param>
        /// <param name="loggedInId">The unique identifier of the sending user.</param>
        /// <param name="content">The text content of the message to send.</param>
        /// <param name="cancellation">A token to monitor for cancellation of the asynchronous operation.</param>
        /// <returns>
        /// <see langword="true"/> if the message was created and persisted successfully; otherwise, <see langword="false"/>.
        /// </returns>
        public Task<bool> SendMessageAsync(int targetId, int loggedInId, string content, CancellationToken cancellation);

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

        /// <summary>
        /// Marks the specified private messages as read by setting <c>read_at</c> and updating <c>updated_at</c>.
        /// </summary>
        /// <param name="privateMessageIds">The collection of private message identifiers to mark as read.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
        /// <returns>
        /// <see langword="true"/> if the operation succeeds or no message IDs need updating; otherwise, <see langword="false"/>.
        /// </returns>
        public Task<bool> MessagesReadAsync(List<int> privateMessageIds, CancellationToken cancellationToken);

        /// <summary>
        /// Retrieves the total number of unread, non-deleted private messages for the specified recipient user.
        /// </summary>
        /// <param name="loggedInUserId">The identifier of the logged-in user receiving the messages.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
        /// <returns>The total count of unread messages for the user.</returns>
        public Task<int> GetUnreadCountAsync(int loggedInUserId, CancellationToken cancellationToken);
    }
}
