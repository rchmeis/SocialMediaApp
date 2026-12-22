using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents the outcome of a student verification check returned from the service layer.
    /// </summary>
    /// <param name="IsSuccess">Indicates whether the student verification succeeded.</param>
    /// <param name="IsTechnicalError">
    /// Indicates whether failure was caused by a technical or infrastructure error
    /// rather than a domain rejection.
    /// </param>
    /// <param name="ErrorMessage">
    /// An optional user-facing or diagnostic message describing why verification failed.
    /// </param>
    /// <param name="NormalizedEmail">
    /// The trimmed, lower-cased email address produced during verification, if available.
    /// </param>
    /// <param name="InstitutionName">
    /// Optional name of the verified educational institution (for example from an identity provider).
    /// </param>
    public sealed record StudentDomainVerificationResult(
    bool IsSuccess,
    bool IsTechnicalError = false,
    string? ErrorMessage = null,
    string? NormalizedEmail = null,
    string? InstitutionName = null)
    {
        /// <summary>
        /// Creates a successful verification result.
        /// </summary>
        /// <param name="normalizedEmail">The normalized student email address.</param>
        /// <param name="institutionName">Optional name of the verified institution.</param>
        /// <returns>A <see cref="StudentDomainVerificationResult"/> with <see cref="IsSuccess"/> set to <c>true</c>.</returns>
        public static StudentDomainVerificationResult Success(
            string normalizedEmail,
            string? institutionName = null) =>
            new(
                IsSuccess: true,
                IsTechnicalError: false,
                ErrorMessage: null,
                NormalizedEmail: normalizedEmail,
                InstitutionName: institutionName);

        /// <summary>
        /// Creates a result representing a domain rejection (for example an unapproved email domain).
        /// </summary>
        /// <param name="errorMessage">The message explaining why the student was not verified.</param>
        /// <returns>A <see cref="StudentDomainVerificationResult"/> with <see cref="IsSuccess"/> set to <c>false</c>.</returns>
        public static StudentDomainVerificationResult Rejected(string errorMessage) =>
            new(
                IsSuccess: false,
                IsTechnicalError: false,
                ErrorMessage: errorMessage);

        /// <summary>
        /// Creates a result representing a technical failure during verification.
        /// </summary>
        /// <param name="errorMessage">The message to surface when the check could not complete.</param>
        /// <returns>
        /// A <see cref="StudentDomainVerificationResult"/> with <see cref="IsSuccess"/> set to <c>false</c>
        /// and <see cref="IsTechnicalError"/> set to <c>true</c>.
        /// </returns>
        public static StudentDomainVerificationResult TechnicalError(string errorMessage) =>
            new(
                IsSuccess: false,
                IsTechnicalError: true,
                ErrorMessage: errorMessage);
    }

    //sealed record: Data-bærere, DTO’er, forespørgsler og svar/resultater
}
