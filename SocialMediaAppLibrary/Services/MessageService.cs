using Microsoft.Extensions.Caching.Memory;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Security;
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
        private readonly IMemoryCache _cache;

        /// <summary>
        /// Maximum number of messages a single user may send within <see cref="MessageRateWindow"/>.
        /// </summary>
        private const int MaxMessagesPerMinute = 10;

        /// <summary>
        /// Duration of the rolling or fixed window used to count sent messages per user.
        /// </summary>
        private static readonly TimeSpan MessageRateWindow = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Duration a user remains blocked from sending messages after reaching <see cref="MaxMessagesPerMinute"/>.
        /// </summary>
        private static readonly TimeSpan MessageLockoutDuration = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Builds the <see cref="IMemoryCache"/> key used to track message rate limits for a specific sender.
        /// </summary>
        /// <param name="userId">The unique identifier of the sending user.</param>
        /// <returns>A cache key scoped to <paramref name="userId"/>.</returns>
        private static string GetMessageRateCacheKey(int userId) => $"msg-rate:{userId}";

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageService"/> class.
        /// </summary>
        /// <param name="privateMessageRepository">The repository used to persist and query private messages.</param>
        public MessageService(IMessageRepository privateMessageRepository, IMemoryCache cache)
        {
            _privateMessageRepository = privateMessageRepository;
            _cache = cache;
        }

        public Task<PrivateMessage> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public Task<bool> CanSendMessageAsync(int userId)
        {
            var cacheKey = GetMessageRateCacheKey(userId);
            var now = DateTimeOffset.UtcNow;

            //First we check the state from cache- is there a lockout and does the current time exceed it
            if (_cache.TryGetValue(cacheKey, out SendMessageAttemptState? state) && state is not null)
            {
                if (state.LockedUntilUtc is not null && now < state.LockedUntilUtc.Value)
                {
                    return Task.FromResult(false);
                }

                if (state.LockedUntilUtc is not null && now >= state.LockedUntilUtc.Value)
                {
                    state.SentMessages = 0;
                    state.WindowStartedUtc = null;
                    state.LockedUntilUtc = null;
                    _cache.Set(cacheKey, state, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = MessageRateWindow
                    });
                }
                //no lockout - reset to 0 sent messages if the MessageRateWindow is exceeded.
                else if (state.WindowStartedUtc is not null && now - state.WindowStartedUtc.Value >= MessageRateWindow)
                {
                    state.SentMessages = 0;
                    state.WindowStartedUtc = now;
                    _cache.Set(cacheKey, state, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = MessageRateWindow
                    });
                }

                return Task.FromResult(state.SentMessages < MaxMessagesPerMinute);
            }
            return Task.FromResult(true);
        }
        

        /// <inheritdoc />
        public Task<GenericPaginatedResult<MessageThreadViewModel>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken)
        {
            return _privateMessageRepository.GetListByIdAsync(loggedInId, targetId, options, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageAsync(int loggedInId, int targetId, string content, CancellationToken cancellationToken)
        {
            bool result = await _privateMessageRepository.SendMessageAsync(loggedInId, targetId, content, cancellationToken);
            
            if (result)
            {
                var cacheKey = GetMessageRateCacheKey(loggedInId);
                var now = DateTimeOffset.UtcNow;

                //First we check for attemptstate in cache 1) create the object or 2) set the windowStarted timespan
                if (!_cache.TryGetValue(cacheKey, out SendMessageAttemptState? state) || state is null)
                {
                    state = new SendMessageAttemptState
                    {
                        SentMessages = 0,
                        WindowStartedUtc = now
                    };
                }
                else if (state.WindowStartedUtc is null || now - state.WindowStartedUtc.Value >= MessageRateWindow)
                {
                    state.SentMessages = 0;
                    state.WindowStartedUtc = now;
                    state.LockedUntilUtc = null;
                }

                state.SentMessages++;

                // Set the time-to-live(TTL) so the cached state outlives any active lockout.
                TimeSpan cacheTtl = MessageRateWindow;
                if (state.SentMessages >= MaxMessagesPerMinute)
                {
                    state.LockedUntilUtc = now.Add(MessageLockoutDuration);
                    cacheTtl = MessageLockoutDuration + TimeSpan.FromMinutes(1);
                }

                _cache.Set(cacheKey, state, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = cacheTtl
                });
            }        
            return result;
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
