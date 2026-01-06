namespace BlazorWebApp.Models
{
    /// <summary>
    /// New file: Centralized, type-safe field type constants
    /// Eliminates string literals and ensures consistency across the application
    /// </summary>
    public static class FieldTypeConstants
    {
        // Text input variants
        public const string Text = "text";
        public const string Email = "email";
        public const string Password = "password";
        public const string Url = "url";
        public const string Tel = "tel";
        public const string Search = "search";

        // Date/Time variants
        public const string Date = "date";
        public const string Time = "time";
        public const string DateTime = "datetime";
        public const string Month = "month";
        public const string Week = "week";

        // Numeric variants
        public const string Number = "number";
        public const string Range = "range";
        public const string Integer = "integer";

        // Selection variants
        public const string Select = "select";
        public const string MultiSelect = "multiselect";
        public const string Checkbox = "checkbox";
        public const string Radio = "radio";

        // Complex types
        public const string Object = "object";
        public const string Array = "array";
        public const string TextArea = "textarea";
        public const string File = "file";
        public const string Color = "color";

        // Get all valid field types for validation
        public static readonly HashSet<string> ValidTypes = new()
        {
            Text, Email, Password, Url, Tel, Search,
            Date, Time, DateTime, Month, Week,
            Number, Range, Integer,
            Select, MultiSelect, Checkbox, Radio,
            Object, Array, TextArea, File, Color
        };

        /// <summary>
        /// Validates if a field type is recognized
        /// </summary>
        public static bool IsValidFieldType(string? fieldType) =>
            !string.IsNullOrEmpty(fieldType) && ValidTypes.Contains(fieldType);
    }
}
