using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    /// <summary>
    /// Defines data access operations for educational institutions, domains, and offered courses.
    /// </summary>
    public interface IInstitutionRepository
    {

        /// <summary>
        /// Retrieves all distinct, non-empty institution email domain names from the database.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A list of trimmed institution domain names; returns an empty list if none are configured.
        /// </returns>
        public Task<List<string>> ReadAllDomainsAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Asynchronously retrieves all institutes matching the specified domain name along with their associated city details.
        /// </summary>
        /// <param name="domain_name">The email or institution domain name used to filter matching institutes.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while connecting to and querying the database.</param>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="Institute"/> objects populated with <see cref="City"/> details for each matching record,
        /// or an empty list when <paramref name="domain_name"/> is null or empty or no matching institutes are found.
        /// </returns>
        public Task<List<Institute>> GetByDomainAsync(string domain_name, CancellationToken cancellationToken);

        /// <summary>
        /// Asynchronously retrieves all courses associated with the specified institute, including each course's field of study.
        /// </summary>
        /// <param name="instituteId">The unique identifier of the institute whose courses should be retrieved. Must be greater than zero.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while connecting to and querying the database.</param>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="Course"/> instances populated with ID, name, and field of study;
        /// or an empty list when <paramref name="instituteId"/> is non-positive or no matching courses are found.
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
        public Task<Course> GetCourseForInstituteAsync(int courseId, int instituteId, CancellationToken cancellationToken);
        public Task<List<Course>> ReadAllCoursesAsync(CancellationToken cancellationToken);
        public Task<List<Institute>> ReadAllAsync(CancellationToken cancellationToken);
    }
}
