using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JoyleeBook.Authentication.Api.Entities
{
    sealed public class PasswordResetToken
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string TokenHash { get; set; } = string.Empty;
        public DateTimeOffset CreatedAtUtc { get; set; }
        public DateTimeOffset ExpiresAtUtc { get; set; }
        public DateTimeOffset? UsedAtUtc { get; set; }
    }

    

    public enum ResetPasswordResult
    {
        Success,
        InvalidOrExpiredToken,
        UserNotFound,
        PasswordMismatch
    }
}