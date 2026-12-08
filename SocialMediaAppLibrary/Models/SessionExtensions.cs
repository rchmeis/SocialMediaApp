using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a verification code and its expiration state.
    /// </summary>
    public class VerificationCode
    {
        /// <summary>
        /// Gets or sets the verification code value.
        /// </summary>
        public string Code { get; set; } = "";

        /// <summary>
        /// Gets or sets the UTC date and time when the verification code expires.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Gets a value indicating whether the verification code has expired based on current UTC time.
        /// </summary>
        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    }

    /// <summary>
    /// Defines string keys used to store and retrieve values in an <see cref="ISession"/>.
    /// </summary>
    public static class SessionKeys
    {
        /// <summary>
        /// Session key for storing signup authentication data.
        /// </summary>
        public const string SignupAuth = "SignupAuth";

        /// <summary>
        /// Session key for storing student signup data.
        /// </summary>
        public const string SignupStudent = "SignupStudent";

        /// <summary>
        /// Session key for storing partner signup data.
        /// </summary>
        public const string SignupPartner = "SignupPartner";

        /// <summary>
        /// Session key for storing onboarding state or data.
        /// </summary>
        public const string Onboarding = "Onboarding";

        /// <summary>
        /// Session key for storing the active verification code.
        /// </summary>
        public const string VerificationCode = "VerificationCode";

        /// <summary>
        /// Session key for storing temporary image data.
        /// </summary>
        public const string ImageSessionKey = "ImageSessionKey";
    }

    /// <summary>
    /// Provides JSON serialization and typed helper extension methods for <see cref="ISession"/>.
    /// </summary>
    public static class SessionExtensions
    {
        /// <summary>
        /// Serializes an object to JSON and stores it in the session under the specified key.
        /// </summary>
        /// <typeparam name="T">The type of the value to serialize.</typeparam>
        /// <param name="session">The session instance to store the value in.</param>
        /// <param name="key">The key under which the serialized value is stored.</param>
        /// <param name="value">The value to serialize and store.</param>
        public static void Set<T>(this ISession session, string key, T value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        /// <summary>
        /// Retrieves and deserializes a JSON-encoded value from the session.
        /// </summary>
        /// <typeparam name="T">The target type to deserialize into.</typeparam>
        /// <param name="session">The session instance to read from.</param>
        /// <param name="key">The key of the stored value.</param>
        /// <returns>
        /// The deserialized value of type <typeparamref name="T"/>, or <see langword="default"/> if the key is missing,
        /// empty, or contains invalid JSON.
        /// </returns>
        public static T? Get<T>(this ISession session, string key)
        {
            string? value = session.GetString(key);

            if (string.IsNullOrEmpty(value))
            {
                return default;
            }

            try
            {
                return JsonSerializer.Deserialize<T>(value);
            }
            catch (JsonException)
            {
                return default;
            }
        }

        /// <summary>
        /// Stores the user's signup authentication details in the session.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <param name="userAuth">The <see cref="UserAuthentication"/> object to store.</param>
        public static void SetUserAuthentication(this ISession session, UserAuthentication userAuth) =>
            session.Set(SessionKeys.SignupAuth, userAuth);

        /// <summary>
        /// Retrieves the user's signup authentication details from the session, or a new <see cref="UserAuthentication"/> instance if none is stored.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <returns>The stored <see cref="UserAuthentication"/> instance or a new default instance.</returns>
        public static UserAuthentication GetUserAuthentication(this ISession session) =>
            session.Get<UserAuthentication>(SessionKeys.SignupAuth) ?? new UserAuthentication();

        /// <summary>
        /// Stores the student signup details in the session.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <param name="student">The <see cref="Student"/> object to store.</param>
        public static void SetStudent(this ISession session, Student student) =>
            session.Set(SessionKeys.SignupStudent, student);

        /// <summary>
        /// Retrieves the student signup details from the session, or a new <see cref="Student"/> instance if none is stored.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <returns>The stored <see cref="Student"/> instance or a new default instance.</returns>
        public static Student GetStudent(this ISession session) =>
            session.Get<Student>(SessionKeys.SignupStudent) ?? new Student();

        /// <summary>
        /// Stores temporary image data in the session.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <param name="image">The <see cref="Image"/> object to store.</param>
        public static void SetImage(this ISession session, Image image) =>
            session.Set(SessionKeys.ImageSessionKey, image);

        /// <summary>
        /// Retrieves temporary image data from the session, or a new <see cref="Image"/> instance if none is stored.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <returns>The stored <see cref="Image"/> instance or a new default instance.</returns>
        public static Image GetImage(this ISession session) =>
            session.Get<Image>(SessionKeys.ImageSessionKey) ?? new Image();

        /// <summary>
        /// Stores the partner signup details in the session.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <param name="partner">The <see cref="Partner"/> object to store.</param>
        public static void SetPartner(this ISession session, Partner partner) =>
            session.Set(SessionKeys.SignupPartner, partner);

        /// <summary>
        /// Retrieves the partner signup details from the session, or a new <see cref="Partner"/> instance if none is stored.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <returns>The stored <see cref="Partner"/> instance or a new default instance.</returns>
        public static Partner GetPartner(this ISession session) =>
            session.Get<Partner>(SessionKeys.SignupPartner) ?? new Partner();

        /// <summary>
        /// Stores the verification code in the session.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <param name="code">The <see cref="VerificationCode"/> object to store.</param>
        public static void SetVerificationCode(this ISession session, VerificationCode code) =>
            session.Set(SessionKeys.VerificationCode, code);

        /// <summary>
        /// Retrieves the verification code from the session, or <see langword="null"/> if not present.
        /// </summary>
        /// <param name="session">The session instance.</param>
        /// <returns>The stored <see cref="VerificationCode"/> instance, or <see langword="null"/> if none is found.</returns>
        public static VerificationCode? GetVerificationCode(this ISession session) =>
            session.Get<VerificationCode>(SessionKeys.VerificationCode);
    }
}