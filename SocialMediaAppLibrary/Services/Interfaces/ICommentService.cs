using System;
using SocialMediaAppLibrary.Models;

namespace SocialMediaAppLibrary.Services.Interfaces;

public interface ICommentService
{
    public Task<Comment> CreateAsync(Comment entity, CancellationToken cancellationToken);
}
