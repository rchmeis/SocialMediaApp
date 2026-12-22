using MySqlConnector.Logging;
using SocialMediaAppLibrary.Validation;
using Xunit;

namespace SocialMediaApp.Tests.Validation;

public class AccountValidationRulesTests
{
    [Theory]
    [InlineData("abc", true)]          // Minimum length (3)
    [InlineData("user_name.12", true)]   // Allowed letters, digits, dot, underscore
    [InlineData("a2345678901234567890", true)] // Maximum length (20)
    [InlineData("ab", false)]          // Too short (2 chars)
    [InlineData("a23456789012345678901", false)] // Too long (21 chars)
    [InlineData("user-name", false)]   // Hyphen not allowed
    [InlineData("user name", false)]   // Whitespace not allowed
    [InlineData("   ", false)]        // Whitespace only
    [InlineData("", false)]            // Empty
    [InlineData(null, false)]          // Null
    public void IsValidUsername_ReturnsExpectedResult(string? username, bool expected)
    {
        bool actual = AccountValidationRules.IsValidUsername(username);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("Passw0rd", true)]     // Minimum length (8) + upper, lower, digit
    [InlineData("MyStr0ng!Pass", true)]
    [InlineData("Passw0r", false)]     // Too short (7 chars)
    [InlineData("password1", false)]   // Missing uppercase letter
    [InlineData("PASSWORD1", false)]   // Missing lowercase letter
    [InlineData("PasswordOnly", false)]// Missing digit
    [InlineData("", false)]            // Empty
    [InlineData(null, false)]          // Null
    public void IsValidPassword_ReturnsExpectedResult(string? password, bool expected)
    {
        bool actual = AccountValidationRules.IsValidPassword(password);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void IsValidPassword_ExceedingMaxLength_ReturnsFalse()
    {
        string tooLongPassword = "A1a" + new string('x', AccountValidationRules.PasswordMaxLength);

        bool actual = AccountValidationRules.IsValidPassword(tooLongPassword);

        Assert.False(actual);
    }

    [Theory]
    [InlineData("student@via.dk", true)]            // Exact domain match
    [InlineData("student@STUDENT.VIA.DK", true)]    // Subdomain + case-insensitive
    [InlineData("  student@via.dk  ", true)]        // Leading/trailing whitespace
    [InlineData("student@otheruni.dk", false)]      // Disallowed domain
    [InlineData("student@notvia.dk", false)]        // Partial suffix without dot boundary
    [InlineData("invalid-email", false)]            // Missing '@'
    [InlineData("student@", false)]                 // Missing domain after '@'
    [InlineData("", false)]                         // Empty
    [InlineData(null, false)]                       // Null
    public void HasAllowedStudentDomain_EvaluatesDomainsAndSubdomains(string? email, bool expected)
    {
        string[] allowedDomains = ["via.dk", "au.dk"];

        bool actual = AccountValidationRules.HasAllowedStudentDomain(email, allowedDomains);

        Assert.Equal(expected, actual);
    }

    //verifying a guard clause.
    //defensive check: if the caller passes no list at all (e.g., a failed query/config load returns null),
    //does HasAllowedStudentDomain safely return false instead of throwing a NullReferenceException?
    [Fact]
    public void HasAllowedStudentDomain_NullAllowedDomains_ReturnsFalse()
    {
        bool actual = AccountValidationRules.HasAllowedStudentDomain("student@via.dk", null!);

        Assert.False(actual);
    }
}