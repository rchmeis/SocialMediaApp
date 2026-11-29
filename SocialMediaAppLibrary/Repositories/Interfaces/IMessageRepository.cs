using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    public interface IMessageRepository : ICrud<PrivateMessage, int>
    {
        public Task<GenericPaginatedResult<PrivateMessage>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken);
        public Task<bool> SendMessageAsync(int targetId, int loggedInId, string content, CancellationToken cancellation);
    }
}
