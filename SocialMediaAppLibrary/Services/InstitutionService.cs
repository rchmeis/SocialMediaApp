using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaAppLibrary.Services
{
    /// <summary>
    /// Service layer responsible for institution, domain, and course lookup operations.
    /// </summary>
    public class InstitutionService : IInstitutionService
    {
        private readonly IInstitutionRepository _institutionRepository;

        /// <summary>
        /// Initializes a new instance of the <see cref="InstitutionService"/> class.
        /// </summary>
        /// <param name="institutionRepository">Repository used to query institution and course data.</param>
        public InstitutionService(IInstitutionRepository institutionRepository)
        {
            _institutionRepository = institutionRepository;
        }

        /// <summary>
        /// Extracts and normalizes the domain portion of an email address.
        /// </summary>
        /// <param name="email">The email address to extract the domain from.</param>
        /// <returns>
        /// The trimmed, lowercase domain name following the <c>@</c> character, or <see langword="null"/>
        /// if <paramref name="email"/> is null, whitespace, missing <c>@</c>, or has no characters after <c>@</c>.
        /// </returns>
        public string? ExtractDomain(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            int atIndex = email.IndexOf('@');
            if (atIndex < 0 || atIndex == email.Length - 1)
            {
                return null;
            }

            return email[(atIndex + 1)..].Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Asynchronously retrieves all institutes matching the specified domain name along with their associated city details.
        /// </summary>
        /// <param name="domainName">The email or institution domain name used to filter matching institutes.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while connecting to and querying the database.</param>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="Institute"/> objects populated with <see cref="City"/> details for each matching record,
        /// or an empty list when <paramref name="domainName"/> is null or empty or no matching institutes are found.
        /// </returns>
        public async Task<List<Institute>> GetByDomainAsync(string domainName, CancellationToken cancellationToken)
        {
            return await _institutionRepository.GetByDomainAsync(domainName, cancellationToken);
        }

        /// <summary>
        /// Asynchronously retrieves all courses associated with the specified institute, ordered by course name.
        /// </summary>
        /// <param name="instituteId">The unique identifier of the institute whose courses should be retrieved.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while retrieving the courses.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a list of <see cref="Course"/>
        /// instances ordered by <see cref="Course.Name"/>, or an empty list if no courses are found.
        /// </returns>
        public async Task<List<Course>> GetCoursesByInstituteIdAsync(int instituteId, CancellationToken cancellationToken)
        {
            List<Course> courses = await _institutionRepository.GetCoursesByInstituteIdAsync(instituteId, cancellationToken);
            return courses.OrderBy(c => c.Name).ToList();
        }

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
        public async Task<Course?> GetCourseForInstituteAsync(int courseId, int instituteId, CancellationToken cancellationToken)
        {
            return await _institutionRepository.GetCourseForInstituteAsync(courseId, instituteId, cancellationToken);
        }

        /// <summary>
        /// Asynchronously retrieves all registered institution domain names.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while querying the data store.</param>
        /// <returns>
        /// A task representing the asynchronous operation, returning a <see cref="List{T}"/> of domain name strings.
        /// </returns>
        public async Task<List<string>> ReadAllDomainsAsync(CancellationToken cancellationToken)
        {
            return await _institutionRepository.ReadAllDomainsAsync(cancellationToken);
        }

       
        public Task<Institute> WriteAsync(Institute entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<Institute?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves all registered institutes from the database.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while querying the data store.</param>
        /// <returns>A list of all registered institutes.</returns>
        public async Task<List<Institute>> ReadAllAsync(CancellationToken cancellationToken)
        {
            return await _institutionRepository.ReadAllAsync(cancellationToken);
        }

        /// <summary>
        /// Asynchronously retrieves all registered courses from the database.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while querying the data store.</param>
        /// <returns>A list of all registered courses.</returns>
        public Task<List<Course>> ReadAllCoursesAsync(CancellationToken cancellationToken)
        {
            return _institutionRepository.ReadAllCoursesAsync(cancellationToken);
        }

        public Task<Institute> UpdateAsync(int id, Institute entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<Institute> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }










        //NEDENSTÅENDE SLETTES NÅR ALLE REPOS HAR ÆNDRET METODER TIL TASK
        public List<Institute> ReadAll()
        {
            throw new NotImplementedException();
        }
        public Institute? ReadById(int id)
        {
            throw new NotImplementedException();
        }

        public Institute Update(int id, Institute entity)
        {
            throw new NotImplementedException();
        }

        public Institute Write(Institute entity)
        {
            throw new NotImplementedException();
        }
        public Institute Delete(int id)
        {
            throw new NotImplementedException();
        }
    }
}