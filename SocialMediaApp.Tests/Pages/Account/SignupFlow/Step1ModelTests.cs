using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using SocialMediaApp.Pages.Account.SignupFlow;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Security;
using SocialMediaAppLibrary.Services.Interfaces;
using System.Diagnostics.CodeAnalysis;
using Xunit;

namespace SocialMediaApp.Tests.Pages.Account.SignupFlow;

public class Step1ModelTests
{
    [Fact]
    public async Task OnPostAsync_RedirectsToStep2_AndStoresUserInSession_WhenInputIsValid()
    {
        // Arrange
        var session = new InMemoryTestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var pageContext = new PageContext { HttpContext = httpContext };
        var tempData = new TempDataDictionary(httpContext, new NoOpTempDataProvider());

        var authService = new FakeUserAuthenticationService
        {
            DuplicateCheckResult = new DuplicateAccountCheck(false, false),
            HashedPasswordResult = "hashed_Student_1234"
        };

        var verificationService = new FakeStudentDomainVerificationService
        {
            ResultToReturn = StudentDomainVerificationResult.Success("student01@via.dk")
        };

        var pageModel = new Step1Model(
            authService,
            NullLogger<Step1Model>.Instance,
            verificationService)
        {
            PageContext = pageContext,
            TempData = tempData,
            Input = new Step1Model.InputModel
            {
                Email = "  Student01@VIA.DK  ",
                Username = "student01",
                Password = "Student_1234",
                RepeatPassword = "Student_1234",
                AcceptTerms = true
            }
        };

        // Act
        IActionResult result = await pageModel.OnPostAsync();

        // Assert
        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Account/SignupFlow/Step2", redirect.PageName);
        Assert.True(pageModel.ModelState.IsValid);
        Assert.Equal("  Student01@VIA.DK  ", verificationService.LastEmailChecked);

        UserAuthentication storedUser = session.GetUserAuthentication();
        Assert.Equal("student01@via.dk", storedUser.Email);
        Assert.Equal("student01", storedUser.Username);
        Assert.Equal("hashed_Student_1234", storedUser.PasswordHashed);
        Assert.Equal(Role.Student, storedUser.Role);
        Assert.False(storedUser.IsVerified);
    }

    [Fact]
    public async Task OnPostAsync_ReturnsPageWithError_AndDoesNotStoreUserInSession_WhenDomainIsNotAllowed()
    {
        // Arrange
        var session = new InMemoryTestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var pageContext = new PageContext { HttpContext = httpContext };

        var authService = new FakeUserAuthenticationService
        {
            DuplicateCheckResult = new DuplicateAccountCheck(false, false),
            HashedPasswordResult = "hashed_Student_1234"
        };

        var verificationService = new FakeStudentDomainVerificationService
        {
            ResultToReturn = StudentDomainVerificationResult.Rejected(
                "Studiemailen skal tilhøre en godkendt uddannelsesinstitution.")
        };

        var pageModel = new Step1Model(
            authService,
            NullLogger<Step1Model>.Instance,
            verificationService)
        {
            PageContext = pageContext,
            Input = new Step1Model.InputModel
            {
                Email = "student01@gmail.com",
                Username = "student01",
                Password = "Student_1234",
                RepeatPassword = "Student_1234",
                AcceptTerms = true
            }
        };

        // Act
        IActionResult result = await pageModel.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.False(pageModel.ModelState.IsValid);
        Assert.True(pageModel.ModelState.ContainsKey("Input.Email"));
        Assert.Empty(session.Keys);
    }

    [Fact]
    public async Task OnPostAsync_ReturnsPageWithModelError_WhenVerificationHasTechnicalError()
    {
        // Arrange
        var session = new InMemoryTestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var pageContext = new PageContext { HttpContext = httpContext };

        var authService = new FakeUserAuthenticationService();
        var verificationService = new FakeStudentDomainVerificationService
        {
            ResultToReturn = StudentDomainVerificationResult.TechnicalError(
                "Kunne ikke bekræfte din studiemail lige nu.")
        };

        var pageModel = new Step1Model(
            authService,
            NullLogger<Step1Model>.Instance,
            verificationService)
        {
            PageContext = pageContext,
            Input = new Step1Model.InputModel
            {
                Email = "student01@via.dk",
                Username = "student01",
                Password = "Student_1234",
                RepeatPassword = "Student_1234",
                AcceptTerms = true
            }
        };

        // Act
        IActionResult result = await pageModel.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.False(pageModel.ModelState.IsValid);
        Assert.True(pageModel.ModelState.ContainsKey(string.Empty));
        Assert.False(pageModel.ModelState.ContainsKey("Input.Email"));
        Assert.Empty(session.Keys);
    }

    [Fact]
    public async Task OnPostAsync_ReturnsPageWithError_AndDoesNotStoreUserInSession_WhenEmailOrUsernameAlreadyExists()
    {
        // Arrange
        var session = new InMemoryTestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var pageContext = new PageContext { HttpContext = httpContext };

        var authService = new FakeUserAuthenticationService
        {
            DuplicateCheckResult = new DuplicateAccountCheck(EmailExists: true, UsernameExists: false),
            HashedPasswordResult = "hashed_Student_1234"
        };

        var verificationService = new FakeStudentDomainVerificationService
        {
            ResultToReturn = StudentDomainVerificationResult.Success("student01@via.dk")
        };

        var pageModel = new Step1Model(
            authService,
            NullLogger<Step1Model>.Instance,
            verificationService)
        {
            PageContext = pageContext,
            Input = new Step1Model.InputModel
            {
                Email = "student01@via.dk",
                Username = "student01",
                Password = "Student_1234",
                RepeatPassword = "Student_1234",
                AcceptTerms = true
            }
        };

        // Act
        IActionResult result = await pageModel.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.False(pageModel.ModelState.IsValid);
        Assert.True(pageModel.ModelState.ContainsKey("Input.Email"));
        Assert.False(pageModel.ModelState.ContainsKey("Input.Username"));
        Assert.Empty(session.Keys);
    }

    [Fact]
    public async Task OnPostAsync_ReturnsPageWithError_AndDoesNotStoreUserInSession_WhenPasswordIsInvalid()
    {
        // Arrange
        var session = new InMemoryTestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var pageContext = new PageContext { HttpContext = httpContext };

        var authService = new FakeUserAuthenticationService();
        var verificationService = new FakeStudentDomainVerificationService();

        var pageModel = new Step1Model(
            authService,
            NullLogger<Step1Model>.Instance,
            verificationService)
        {
            PageContext = pageContext,
            Input = new Step1Model.InputModel
            {
                Email = "student01@via.dk",
                Username = "student01",
                Password = "weak",
                RepeatPassword = "weak",
                AcceptTerms = true
            }
        };

        // Act
        IActionResult result = await pageModel.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.False(pageModel.ModelState.IsValid);
        Assert.Empty(session.Keys);
    }

    [Fact]
    public async Task OnPostAsync_ReturnsPageWithError_AndDoesNotStoreUserInSession_WhenUsernameIsInvalid()
    {
        // Arrange
        var session = new InMemoryTestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var pageContext = new PageContext { HttpContext = httpContext };

        var authService = new FakeUserAuthenticationService();
        var verificationService = new FakeStudentDomainVerificationService();

        var pageModel = new Step1Model(
            authService,
            NullLogger<Step1Model>.Instance,
            verificationService)
        {
            PageContext = pageContext,
            Input = new Step1Model.InputModel
            {
                Email = "student01@via.dk",
                Username = "invalid name!",
                Password = "Student_1234",
                RepeatPassword = "Student_1234",
                AcceptTerms = true
            }
        };

        // Act
        IActionResult result = await pageModel.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.False(pageModel.ModelState.IsValid);
        Assert.Empty(session.Keys);
    }

    private sealed class NoOpTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object?> LoadTempData(HttpContext context) => new Dictionary<string, object?>();
        public void SaveTempData(HttpContext context, IDictionary<string, object?> values) { }
    }

    private sealed class FakeStudentDomainVerificationService : IStudentDomainVerificationService
    {
        public StudentDomainVerificationResult ResultToReturn { get; set; } =
            StudentDomainVerificationResult.Success("student01@via.dk");

        public string? LastEmailChecked { get; private set; }

        public Task<StudentDomainVerificationResult> VerifyStudentDomainAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            LastEmailChecked = email;
            return Task.FromResult(ResultToReturn);
        }
    }

    private sealed class FakeUserAuthenticationService : IUserAuthenticationService
    {
        public DuplicateAccountCheck DuplicateCheckResult { get; set; } = new(false, false);
        public string HashedPasswordResult { get; set; } = "hashed_password";

        public Task<LoginCheckResult> AuthenticateAsync(string emailOrUsername, string password, CancellationToken cancellationtoken)
            => throw new NotImplementedException();

        public Task<DuplicateAccountCheck> CheckDuplicateAccountAsync(
            string email,
            string username,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DuplicateCheckResult);

        public Task<UserAuthentication> DeleteAsync(int id, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public string HashPassword(UserAuthentication entity, string password)
            => HashedPasswordResult;

        public Task<List<UserAuthentication>> ReadAllAsync(CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<UserAuthentication?> ReadByIdAsync(int id, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<UserAuthentication> UpdateAsync(int id, UserAuthentication entity, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<UserAuthentication> WriteAsync(UserAuthentication entity, CancellationToken cancellationToken)
            => throw new NotImplementedException();
    }

    private sealed class InMemoryTestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = [];

        public bool IsAvailable => true;
        public string Id => "test-session-id";
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);

        public void Set(string key, byte[] value) => _store[key] = value;

        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value)
            => _store.TryGetValue(key, out value);
    }
}