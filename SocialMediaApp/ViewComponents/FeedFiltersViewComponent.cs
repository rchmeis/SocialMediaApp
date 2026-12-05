using Microsoft.AspNetCore.Mvc;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaApp.ViewComponents
{
    public class FeedFiltersViewComponent : ViewComponent
    {
        private readonly IInstitutionService _institutionService;
        private readonly IInterestService _interestService;

        public FeedFiltersViewComponent(IInstitutionService institutionService, IInterestService interestService)
        {
            _institutionService = institutionService;
            _interestService = interestService;
        }

        public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken)
        {
            List<Institute> institutes = await _institutionService.ReadAllAsync(CancellationToken.None);
            List<Interest> interests = await _interestService.ReadAllAsync(CancellationToken.None);
            List<Course> courses = await _institutionService.ReadAllCoursesAsync(CancellationToken.None);

            FeedFiltersViewModel model = new FeedFiltersViewModel
            {
                InstitutionOptions = institutes.OrderBy(x => x.Name).ToDictionary(x => x.Id, x => x.Name),
                InterestOptions = interests.OrderBy(x => x.Name).ToDictionary(x => x.Id, x => x.Name),
                CourseOptions = courses.OrderBy(x => x.Name).ToDictionary(x => x.Id, x => x.Name),
            };

            return View(model);
        }

        public sealed record FeedFiltersViewModel
        {
            public FilterOptions FilterOptions { get; set; } = new FilterOptions();
            public Dictionary<int, string> InstitutionOptions { get; set; } = new Dictionary<int, string>();
            public Dictionary<int, string> InterestOptions { get; set; } = new Dictionary<int, string>();
            public Dictionary<int, string> CourseOptions { get; set; } = new Dictionary<int, string>();
        }
    }
}