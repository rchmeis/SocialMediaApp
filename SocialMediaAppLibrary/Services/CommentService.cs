using System;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaAppLibrary.Services;

public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;

    public CommentService(ICommentRepository commentRepository)
    {
        _commentRepository = commentRepository;
    }

    public Task<Comment> CreateAsync(Comment entity, CancellationToken cancellationToken)
    {
        return _commentRepository.WriteAsync(entity, cancellationToken);
    }
}
