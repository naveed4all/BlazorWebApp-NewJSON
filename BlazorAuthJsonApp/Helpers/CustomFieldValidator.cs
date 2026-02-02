namespace BlazorAuthJsonApp.Helpers
{
    public static class CustomFieldValidator
    {
        public static bool ValidateEmail(string email)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(
                email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        public static bool ValidatePassword(string password)
        {
            return password.Length >= 8 &&
                   password.Any(char.IsUpper) &&
                   password.Any(char.IsDigit) &&
                   password.Any(ch => !char.IsLetterOrDigit(ch));
        }

        public static bool ValidateGuid(string guid)
        {
            return Guid.TryParse(guid, out _);
        }
    }
}
