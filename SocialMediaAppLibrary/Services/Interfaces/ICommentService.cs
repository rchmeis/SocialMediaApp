using System;
using SocialMediaAppLibrary.Models;

namespace SocialMediaAppLibrary.Services.Interfaces;

public interface ICommentService
{
    public Task<Comment> CreateAsync(Comment entity, CancellationToken cancellationToken);
    public Task<GenericPaginatedResult<Comment>> ReadPostCommentsAsync(int postId, PaginationOptions paginationOptions, CancellationToken cancellationToken);
    public Task<Comment> UpdateAsync(Comment entity, CancellationToken cancellationToken);
    public Task<Comment?> ReadByIdAsync(int id, CancellationToken cancellationToken);
    public Task<Comment> DeleteAsync(int id, CancellationToken cancellationToken);

}
