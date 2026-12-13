using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SocialMediaApp.Security;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaApp.Pages.Posts
{
    public class PostDetailsModel : PageModel
    {
        private readonly IPostService _postService;
        private readonly ILikeService _likeService;
        private readonly ICommentService _commentService;

        /// <summary>
        /// Gets or sets the post being displayed.
        /// </summary>
        public Post PostDetails { get; set; } = new Post();

        /// <summary>
        /// Gets or sets the paginated list of comments for the post.
        /// </summary>
        public GenericPaginatedResult<Comment> Comments { get; set; } = new GenericPaginatedResult<Comment>();

        /// <summary>
        /// Gets or sets a value indicating whether the current user has liked the post.
        /// </summary>
        public bool IsLiked { get; set; } = false;

        /// <summary>
        /// Gets or sets the IDs of the comments on the current page that the signed-in user has liked.
        /// </summary>
        public HashSet<int> LikedCommentIds { get; set; } = new HashSet<int>();

        /// <summary>
        /// Gets or sets the user ID of the currently signed-in user.
        /// </summary>
        public int LoggedInUserId { get; set; }

        /// <summary>
        /// Gets or sets the current page number for comment pagination, bound from the query string.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        [FromQuery(Name = "page")]
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets the raw return URL bound from the query string or form.
        /// </summary>
        [BindProperty(SupportsGet = true)]
        public string? ReturnUrl { get; set; }

        /// <summary>
        /// Gets or sets a validated local return URL, defaulting to the Feed page.
        /// </summary>
        public string SafeReturnUrl { get; set; } = "/Feed";

        /// <summary>
        /// Gets or sets the comment being created by the user.
        /// </summary>
        [BindProperty]
        public Comment Comment { get; set; } = new Comment();

        [BindProperty] public string UpdatedComment { get; set; } = "";

        /// <summary>
        /// Initializes a new instance of the <see cref="PostDetailsModel"/> class.
        /// </summary>
        /// <param name="postService">Service used to retrieve post details.</param>
        /// <param name="likeService">Service used to check and toggle post likes.</param>
        /// <param name="commentService">Service used to create and manage comments.</param>
        public PostDetailsModel(IPostService postService, ILikeService likeService, ICommentService commentService)
        {
            _postService = postService;
            _likeService = likeService;
            _commentService = commentService;
        }

        /// <summary>
        /// Handles GET requests for a post's details page.
        /// </summary>
        /// <param name="postId">The identifier of the post to load.</param>
        /// <param name="returnUrl">Optional local return URL from the referring page.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
        /// <returns>The rendered page or <see cref="NotFoundResult"/> if the post does not exist.</returns>
        public async Task<IActionResult> OnGetAsync(string? returnUrl, int postId, CancellationToken cancellationToken)
        {
            Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);

            if (post == null)
            {
                return NotFound();
            }

            PostDetails = post;

            LoggedInUserId = User.GetUserId();

            SafeReturnUrl = ResolveSafeReturnUrl(returnUrl);

            PaginationOptions paginationOptions = new PaginationOptions
            { 
                PageNumber = PageNumber,
                PageSize = 20
            };

            Comments = await _commentService.ReadPostCommentsAsync(postId, paginationOptions, cancellationToken);

            // checking if comments are liked
            foreach (Comment comment in Comments.Items)
            {
                CommentLike commentKey = new CommentLike(LoggedInUserId, comment.Id);

                if (await _commentService.IsLikedCommentAsync(commentKey, cancellationToken))
                {
                    LikedCommentIds.Add(comment.Id);
                }
            }

            IsLiked = await _likeService.IsLikedAsync(new PostLike(LoggedInUserId, postId), cancellationToken);

            return Page();
        }


        /// <summary>
        /// Handles POST requests to like the current post and redirect back to the details page.
        /// </summary>
        /// <param name="postId">The identifier of the post to like.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
        /// <returns>A redirect to the post details page or <see cref="NotFoundResult"/>.</returns>
        public async Task<IActionResult> OnPostLikeAsync(int postId, CancellationToken cancellationToken)
        {
            Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);

            if (post == null)
            {
                return NotFound();
            }

            LoggedInUserId = User.GetUserId();
            SafeReturnUrl = ResolveSafeReturnUrl(ReturnUrl);            

            PostLike key = new PostLike() { 
                UserId = LoggedInUserId, 
                PostId = postId 
            };

            try                                                        
            {                                                          
                await _likeService.LikeAsync(key, cancellationToken);
            }                                                          
            catch (Exception)                                          
            {                                                          
                TempData["Error"] = "Noget gik galt, prøv igen.";      
            }                 

            return RedirectToPage(new { postId, returnUrl = ReturnUrl });
        }

        /// <summary>
        /// Handles POST requests to remove a like from the current post and redirect back to the details page.
        /// </summary>
        /// <param name="postId">The identifier of the post to unlike.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
        /// <returns>A redirect to the post details page or <see cref="NotFoundResult"/>.</returns>
        public async Task<IActionResult> OnPostUnlikeAsync(int postId, CancellationToken cancellationToken)
        {
            Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);

            if (post == null)
            {
                return NotFound();
            }

            LoggedInUserId = User.GetUserId();
            SafeReturnUrl = ResolveSafeReturnUrl(ReturnUrl);

            PostLike key = new PostLike()
            {
                UserId = LoggedInUserId,
                PostId = postId
            };

            try
            {
                await _likeService.UnlikeAsync(key, cancellationToken);

            }
            catch (Exception)
            {
                TempData["Error"] = "Noget gik galt, prøv igen.";
            }

            return RedirectToPage(new { postId, returnUrl = ReturnUrl });
        }

        public async Task<IActionResult> OnPostAddCommentAsync(int postId, CancellationToken cancellationToken)
        {
            // if user tries to send empty comment with only spaces, it gets catched here
            string commentsUrl = $"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments";

            if (string.IsNullOrWhiteSpace(Comment?.Content))           
            {                                                          
                TempData["Error"] = "Kommentaren må ikke være tom.";   
                return Redirect(commentsUrl);                          
            }  
            
            Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);

            if (post == null)
            {
                return NotFound();
            }

            LoggedInUserId = User.GetUserId();

            // Create a new Comment object with the provided content and associate it with the current user and post
            Comment = new Comment
            {
                Author = new UserSummary { Id = LoggedInUserId },
                Post = new Post { Id = postId },
                Content = Comment.Content
            };

            try
            {
                await _commentService.CreateAsync(Comment, cancellationToken);
            }
            catch (Exception)                                          
            {                                                          
                TempData["Error"] = "Kunne ikke gemme kommentaren, prøv igen.";   
            }   

            return Redirect($"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments");
        }

        /// <summary>
        /// Handles POST requests to edit an existing comment and redirect back to the comments section.
        /// Only the author of the comment is allowed to edit it.
        /// </summary>
        /// <param name="postId">The identifier of the post the comment belongs to.</param>
        /// <param name="commentId">The identifier of the comment to edit.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
        /// <returns>
        /// A redirect to the post details page, <see cref="NotFoundResult"/> if the comment does not exist
        /// or does not belong to the post, or a 403 Forbidden status if the user is not the comment's author.
        /// </returns>
        public async Task<IActionResult> OnPostEditCommentAsync(int postId, int commentId, CancellationToken cancellationToken)
        {
            LoggedInUserId = User.GetUserId();
            
            try
            {
                Comment? comment = await _commentService.ReadByIdAsync(commentId, cancellationToken);

                if (comment == null || comment.Post.Id != postId)
                {
                    return NotFound();
                }

                if (comment.Author.Id != LoggedInUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }
                
                comment.Content = UpdatedComment;
                await _commentService.UpdateAsync(comment, cancellationToken);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Kunne ikke redigere besked, prøv igen senere";
            }
            
            return Redirect($"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments");
        }

        
        /// <summary>
        /// Handles POST requests to soft-delete a comment and redirect back to the comments section.
        /// The comment can be deleted by its author or by the owner of the post.
        /// </summary>
        /// <param name="postId">The identifier of the post the comment belongs to.</param>
        /// <param name="commentId">The identifier of the comment to delete.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
        /// <returns>
        /// A redirect to the post details page, <see cref="NotFoundResult"/> if the comment or post does not exist
        /// or the comment does not belong to the post, or a 403 Forbidden status if the user is neither
        /// the comment's author nor the post's owner.
        /// </returns>
        public async Task<IActionResult> OnPostDeleteCommentAsync(int postId, int commentId, CancellationToken cancellationToken)
        {
            LoggedInUserId = User.GetUserId();
            
            string commentsUrl = $"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments";   

            Comment? comment;                                          
            Post? post;                                                
            try                                                        
            {                                                          
                comment = await _commentService.ReadByIdAsync(commentId, cancellationToken);   
                post = await _postService.ReadByIdAsync(postId, cancellationToken);            
            }                                                          
            catch (Exception)                                          
            {                                                          
                TempData["Error"] = "Noget gik galt, prøv igen.";     
                return Redirect(commentsUrl);                          
            }    

            if (comment == null || post == null || comment.Post.Id != postId)
            {
                return NotFound();
            }

            if (comment.Author.Id != LoggedInUserId && post.Author.Id != LoggedInUserId)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            try
            {
                TempData["Success"] = "Kommentar er nu slettet";
                await _commentService.DeleteAsync(commentId, cancellationToken);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Kunne ikke slette besked, prøv igen senere";
            }
            
            return Redirect($"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments");
        }


        public async Task<IActionResult> OnPostLikeCommentAsync(int postId, int commentId,
            CancellationToken cancellationToken)
        {

            try
            {
                LoggedInUserId = User.GetUserId();

                Comment? comment = await _commentService.ReadByIdAsync(commentId, cancellationToken);
                Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);
            
                if (comment == null || post == null || comment.Post.Id != postId)
                {
                    return NotFound();
                }

                CommentLike commentKey = new CommentLike(LoggedInUserId, commentId);

                await _commentService.LikeCommentAsync(commentKey, cancellationToken);
            }
            
            catch (Exception ex)
            {
                TempData["Error"] = "Der opstod en fejl ved at like opslaget, prøv igen senere";
            }
            
            return Redirect($"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments");

        }

        public async Task<IActionResult> OnPostUnlikeCommentAsync(int postId, int commentId,
            CancellationToken cancellationToken)
        {
            try
            {
                LoggedInUserId = User.GetUserId();

                Comment? comment = await _commentService.ReadByIdAsync(commentId, cancellationToken);
                Post? post = await _postService.ReadByIdAsync(postId, cancellationToken);
            
                if (comment == null || post == null || comment.Post.Id != postId)
                {
                    return NotFound();
                }
            
                CommentLike commentKey = new CommentLike(LoggedInUserId, commentId);

                await _commentService.UnlikeCommentAsync(commentKey, cancellationToken);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Der opstod en fejl ved at unlike opslaget, prøv igen senere";
            }
            
            return Redirect($"{Url.Page("/Posts/PostDetails", new { postId, returnUrl = ReturnUrl })}#comments");
        }

        /// <summary>
        /// Generates the URL for a specific comment page while preserving the post ID and current return URL.
        /// </summary>
        /// <param name="page">The 1-based comment page number to generate the URL for.</param>
        /// <returns>A URL pointing to the post details page for the requested comment page.</returns>
        public string GetPageUrl(int page)
        {
            string baseUrl = Url.Page("/Posts/PostDetails", new { postId = PostDetails.Id, returnUrl = ReturnUrl })!;
            return QueryHelpers.AddQueryString(baseUrl, "page", page.ToString());
            //return QueryHelpers.AddQueryString(Url.Page("/Posts/PostDetails")!, "page", page.ToString());
        }

        /// <summary>
        /// Validates that <paramref name="candidateUrl"/> is a local URL and falls back to <c>/Feed</c>.
        /// </summary>
        /// <param name="candidateUrl">The candidate URL to validate.</param>
        /// <returns>A safe local URL string.</returns>
        private string ResolveSafeReturnUrl(string? candidateUrl)
        {
            if (!string.IsNullOrWhiteSpace(candidateUrl) && Url.IsLocalUrl(candidateUrl))
            {
                return candidateUrl;
            }

            return Url.Page("/Feed") ?? "/Feed";
        }
    }
}
