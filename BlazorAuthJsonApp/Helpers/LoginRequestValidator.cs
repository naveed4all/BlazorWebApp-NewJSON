using BlazorAuthJsonApp.Models;
using FluentValidation;
using System.Text.RegularExpressions;

namespace BlazorAuthJsonApp.Helpers
{
    public class LoginRequestValidator : AbstractValidator<LoginRequest>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.MessageHeader)
                .NotNull()
                .WithMessage("Message header is required");

            RuleFor(x => x.UserCredentials)
                .NotNull()
                .WithMessage("User credentials are required")
                .SetValidator(new UserCredentialsValidator());
        }
    }

    public class UserCredentialsValidator : AbstractValidator<UserCredentials>
    {
        public UserCredentialsValidator()
        {
            RuleFor(x => x.UserName)
                .NotEmpty()
                .WithMessage("Login name is required")
                .MaximumLength(100)
                .WithMessage("Login name cannot exceed 100 characters")
                .Must(BeValidLoginName)
                .WithMessage("Login name contains invalid characters");

            RuleFor(x => x.Password)
                .NotEmpty()
                .WithMessage("Password is required")
                .MinimumLength(8)
                .WithMessage("Password must be at least 8 characters")
                .Must(ContainUppercase)
                .WithMessage("Password must contain at least one uppercase letter")
                .Must(ContainDigit)
                .WithMessage("Password must contain at least one digit")
                .Must(ContainSpecialChar)
                .WithMessage("Password must contain at least one special character");

            RuleFor(x => x.TerminalId)
                .NotEmpty()
                .WithMessage("Terminal ID is required")
                .MaximumLength(50)
                .WithMessage("Terminal ID cannot exceed 50 characters")
                .Must(BeValidGuid)
                .WithMessage("Terminal ID must be a valid GUID");
        }

        private bool BeValidLoginName(string loginName)
        {
            if (string.IsNullOrEmpty(loginName)) return false;
            return Regex.IsMatch(loginName, @"^[a-zA-Z0-9._@-]+$");
        }

        private bool ContainUppercase(string password)
        {
            return Regex.IsMatch(password, @"[A-Z]");
        }

        private bool ContainDigit(string password)
        {
            return Regex.IsMatch(password, @"\d");
        }

        private bool ContainSpecialChar(string password)
        {
            return Regex.IsMatch(password, @"[!@#$%^&*(),.?""':{}|<>]");
        }

        private bool BeValidGuid(string terminalId)
        {
            return Guid.TryParse(terminalId, out _);
        }

    }
}
