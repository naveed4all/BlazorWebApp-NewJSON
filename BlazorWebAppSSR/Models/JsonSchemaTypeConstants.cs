namespace BlazorWebApp.Models
{
    /// <summary>
    /// New file: Centralized JSON Schema type constants per draft-07 spec
    /// Maps JSON Schema types to corresponding C# types and provides validation
    /// </summary>
    public static class JsonSchemaTypeConstants
    {
        // JSON Schema primitive types (draft-07)
        public const string String = "string";
        public const string Number = "number";
        public const string Integer = "integer";
        public const string Boolean = "boolean";
        public const string Array = "array";
        public const string Object = "object";
        public const string Null = "null";

        public static readonly HashSet<string> ValidTypes = new()
        {
            String, Number, Integer, Boolean, Array, Object, Null
        };

        public static bool IsValidType(string? type) =>
            !string.IsNullOrEmpty(type) && ValidTypes.Contains(type.ToLower());

        public static bool IsNumericType(string? type) =>
            type is Number or Integer;

        public static bool IsComplexType(string? type) =>
            type is Array or Object;

        public static bool IsStringType(string? type) =>
            type == String;
    }
}
