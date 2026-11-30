using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services
{
    public class MessageService : IMessageService
    {
        private readonly IMessageRepository _privateMessageRepository;
        public MessageService(IMessageRepository privateMessageRepository)
        {
            _privateMessageRepository = privateMessageRepository;
        }

        public Task<PrivateMessage> WriteAsync(PrivateMessage entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
        public Task<PrivateMessage> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
        public Task<PrivateMessage> UpdateAsync(int id, PrivateMessage entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<List<PrivateMessage>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
        public Task<PrivateMessage?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves a paginated list of non-deleted private messages exchanged between the logged-in user and the target user.
        /// </summary>
        /// <param name="loggedInId">The ID of the currently authenticated user.</param>
        /// <param name="targetId">The ID of the other user in the conversation.</param>
        /// <param name="options">Pagination settings specifying the page number and page size.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing matching <see cref="PrivateMessage"/> items and pagination metadata.
        /// </returns>
        public Task<GenericPaginatedResult<PrivateMessage>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.GetListByIdAsync(loggedInId, targetId, options, cancellationToken);
        }

        /// <summary>
        /// Sends a new private message from the logged-in user to the target user.
        /// </summary>
        /// <param name="loggedInId">The ID of the user sending the message (<c>from_user_id</c>).</param>
        /// <param name="targetId">The ID of the user receiving the message (<c>to_user_id</c>).</param>
        /// <param name="content">The text content of the message.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
        /// <returns>
        /// <see langword="true"/> if the message was persisted; otherwise, <see langword="false"/>.
        /// </returns>
        public Task<bool> SendMessageAsync(int loggedInId, int targetId, string content, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.SendMessageAsync(loggedInId, targetId, content, cancellationToken);
        }

        public Task<GenericPaginatedResult<ConversationViewModel>> GetConversationsAsync(int loggedInUserId, PaginationOptions pagination, CancellationToken cancellationToken = default)
        {
            return _privateMessageRepository.GetConversationsAsync(loggedInUserId, pagination, cancellationToken);
        }
    }
}
