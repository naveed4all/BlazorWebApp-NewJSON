namespace BlazorWebApp.Models
{
    public sealed class FormSubmitResult
    {
        public bool IsValid { get; private set; }
        public Dictionary<string, object?>? Data { get; private set; }
        public List<string> Errors { get; private set; } = new();

        public static FormSubmitResult Success(Dictionary<string, object?> data)
            => new() { IsValid = true, Data = data };

        public static FormSubmitResult Invalid(List<string> errors)
            => new() { IsValid = false, Errors = errors };
    }
}
