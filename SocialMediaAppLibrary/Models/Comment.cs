using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    public class Comment
    {
        /// <summary>
        /// Gets or sets the unique identifier for the comment.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the author of the comment.
        /// </summary>
        public UserSummary Author { get; set; }

        /// <summary>
        /// Gets or sets the content of the comment.
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// Gets or sets the post associated with the comment.
        /// </summary>
        public Post Post { get; set; }

        // public List<UserSummary> LikedBy { get; set; } = new List<UserSummary>();

        /// <summary>
        /// Gets or sets the timestamp when the comment was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the timestamp when the comment was last updated.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the timestamp when the comment was deleted.
        /// </summary>
        public DateTime? DeletedAt { get; set; }
        
        /// <summary>
        /// Gets or sets the number of likes the comment has received.
        /// </summary>
        public int LikesCount { get; set; } = 0;

        public Comment() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Comment"/> class with the specified properties.
        /// </summary>
        /// <param name="id">The unique identifier for the comment.</param>
        /// <param name="author">The author of the comment.</param>
        /// <param name="content">The content of the comment.</param>
        /// <param name="post">The post associated with the comment.</param>
        /// <param name="createdAt">The timestamp when the comment was created.</param>
        /// <param name="updatedAt">The timestamp when the comment was last updated.</param>
        /// <param name="deletedAt">The timestamp when the comment was deleted.</param>
        public Comment(int id, UserSummary author, string content, Post post, DateTime createdAt, DateTime? updatedAt = null, DateTime? deletedAt = null)
        {
            Id = id;
            Author = author;
            Content = content;
            Post = post;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
            DeletedAt = deletedAt;
        }

        public override string ToString()
        {
            return $"Comment [Id={Id}, Author={Author}, Content={Content}, Post={Post}, CreatedAt={CreatedAt}, UpdatedAt={UpdatedAt}, DeletedAt={DeletedAt}]";
        }

        /// <summary>
        /// Return a human-readable string representing the relative time since the post was created.
        /// </summary>
        /// <returns>A string representing the relative time elapsed.</returns>
        public string TimeAgo()
        {
            return TimeFormatter.FormatRelativeTime(CreatedAt);
        }
    }
}
