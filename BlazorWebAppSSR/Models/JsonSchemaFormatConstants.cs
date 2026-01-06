namespace BlazorWebApp.Models
{
    /// <summary>
    /// New file: Centralized JSON Schema format constants per draft-07 spec
    /// Ensures consistency with JSON Schema standard format definitions
    /// </summary>
    public static class JsonSchemaFormatConstants
    {
        // String formats (draft-07 standard)
        public const string Email = "email";
        public const string Hostname = "hostname";
        public const string Ipv4 = "ipv4";
        public const string Ipv6 = "ipv6";
        public const string Uri = "uri";
        public const string UriReference = "uri-reference";
        public const string Iri = "iri";
        public const string IriReference = "iri-reference";

        // Date/Time formats
        public const string Date = "date";
        public const string Time = "time";
        public const string DateTime = "date-time";

        // Other formats
        public const string Json = "json-pointer";
        public const string RelativeJsonPointer = "relative-json-pointer";
        public const string Regex = "regex";
        public const string Phone = "phone";

        public static readonly HashSet<string> ValidFormats = new()
        {
            Email, Hostname, Ipv4, Ipv6, Uri, UriReference, Iri, IriReference,
            Date, Time, DateTime,
            Json, RelativeJsonPointer, Regex, Phone
        };

        public static bool IsValidFormat(string? format) =>
            string.IsNullOrEmpty(format) || ValidFormats.Contains(format);
    }
}
