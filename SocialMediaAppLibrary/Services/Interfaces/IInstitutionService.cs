using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IInstitutionService
    {
        /// <summary>
        /// Asynchronously retrieves all registered institution domain names.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while querying the data store.</param>
        /// <returns>
        /// A task representing the asynchronous operation, returning a <see cref="List{T}"/> of domain name strings.
        /// </returns>
        public Task<List<string>> ReadAllDomainsAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Asynchronously retrieves all institutes matching the specified domain name along with their associated city details.
        /// </summary>
        /// <param name="domain_name">The email or institution domain name used to filter matching institutes.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while connecting to and querying the database.</param>
        /// <returns>
        /// A task representing the asynchronous operation, returning a <see cref="List{T}"/> of <see cref="Institute"/> objects
        /// populated with <see cref="City"/> details for each matching record, or an empty list when
        /// <paramref name="domain_name"/> is null or empty or no matching institutes are found.
        /// </returns>
        public Task<List<Institute>> GetByDomainAsync(string domain_name, CancellationToken cancellationToken);

        /// <summary>
        /// Extracts and normalizes the domain portion of an email address.
        /// </summary>
        /// <param name="email">The email address to extract the domain from.</param>
        /// <returns>
        /// The trimmed, lowercase domain name following the <c>@</c> character, or <see langword="null"/>
        /// if <paramref name="email"/> is null, whitespace, missing <c>@</c>, or has no characters after <c>@</c>.
        /// </returns>
        public string? ExtractDomain(string? email);

        /// <summary>
        /// Asynchronously retrieves all courses associated with the specified institute, ordered by course name.
        /// </summary>
        /// <param name="instituteId">The unique identifier of the institute whose courses should be retrieved.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while retrieving the courses.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a list of <see cref="Course"/>
        /// instances ordered by <see cref="Course.Name"/>, or an empty list if no courses are found.
        /// </returns>
        public Task<List<Course>> GetCoursesByInstituteIdAsync(int instituteId, CancellationToken cancellationToken);

        /// <summary>
        /// Retrieves a <see cref="Course"/> by its identifier only if it is associated with the specified institute.
        /// </summary>
        /// <param name="courseId">The unique identifier of the course.</param>
        /// <param name="instituteId">The unique identifier of the institute to verify association against.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous database operations.</param>
        /// <returns>
        /// A task representing the asynchronous operation, returning the matching <see cref="Course"/>
        /// with its field of study populated, or <see langword="null"/> if the IDs are non-positive or no matching
        /// course is offered by the specified institute.
        /// </returns>
        public Task<Course?> GetCourseForInstituteAsync(int courseId, int instituteId, CancellationToken cancellationToken);
        public Task<List<Course>> ReadAllCoursesAsync(CancellationToken cancellationToken);
        public Task<List<Institute>> ReadAllAsync(CancellationToken cancellationToken);
    }
}