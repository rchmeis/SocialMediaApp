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
        public Task<bool> SendMessageAsync(int targetId, int loggedInId, string content, CancellationToken cancellation);
    }
}
