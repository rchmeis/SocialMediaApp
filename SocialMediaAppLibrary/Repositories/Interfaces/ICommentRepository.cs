using System;
using SocialMediaAppLibrary.Models;

namespace SocialMediaAppLibrary.Repositories.Interfaces;

public interface ICommentRepository : ICrud<Comment, int>
{
    public Task<GenericPaginatedResult<Comment>> ReadPostCommentsAsync(int postId, PaginationOptions paginationOptions, CancellationToken cancellationToken);
    public Task<Comment> UpdateAsync(Comment entity, CancellationToken cancellationToken);
    public Task<bool> IsLikedCommentAsync(CommentLike key, CancellationToken cancellationToken);
    public Task LikeCommentAsync(CommentLike key, CancellationToken cancellationToken);
    public Task UnlikeCommentAsync(CommentLike key, CancellationToken cancellationToken);
    
}
