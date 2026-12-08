using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents the result of checking whether an email address or username is already in use.
    /// </summary>
    /// <param name="EmailExists">Indicates whether an account with the specified email address already exists.</param>
    /// <param name="UsernameExists">Indicates whether an account with the specified username already exists.</param>
    public readonly record struct DuplicateAccountCheck(bool EmailExists, bool UsernameExists);
}
