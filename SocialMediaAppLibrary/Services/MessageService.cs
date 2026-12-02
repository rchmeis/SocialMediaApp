using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services
{
    /// <summary>
    /// Provides business logic and orchestration for private messaging operations.
    /// </summary>
    public class MessageService : IMessageService
    {
        private readonly IMessageRepository _privateMessageRepository;

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageService"/> class.
        /// </summary>
        /// <param name="privateMessageRepository">The repository used to persist and query private messages.</param>
        public MessageService(IMessageRepository privateMessageRepository)
        {
            _privateMessageRepository = privateMessageRepository;
        }

        public Task<PrivateMessage> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
     

        /// <inheritdoc />
        public Task<GenericPaginatedResult<MessageThreadViewModel>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.GetListByIdAsync(loggedInId, targetId, options, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> SendMessageAsync(int loggedInId, int targetId, string content, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.SendMessageAsync(loggedInId, targetId, content, cancellationToken);
        }

        /// <inheritdoc />
        public Task<GenericPaginatedResult<ConversationViewModel>> GetConversationsAsync(int loggedInUserId, PaginationOptions pagination, CancellationToken cancellationToken = default)
        {
            return _privateMessageRepository.GetConversationsAsync(loggedInUserId, pagination, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> MessagesReadAsync(List<int> privateMessageIds, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.MessagesReadAsync(privateMessageIds, cancellationToken);
        }

        /// <inheritdoc/>
        public Task<int> GetUnreadCountAsync(int loggedInUserId, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.GetUnreadCountAsync(loggedInUserId, cancellationToken);
        }
    }
}
