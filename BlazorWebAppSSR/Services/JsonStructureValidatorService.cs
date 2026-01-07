using BlazorWebApp.Models;
using BlazorWebApp.Models.JsonSchema;
using System.Text.Json;

namespace BlazorWebApp.Services
{
    public class JsonStructureValidatorService
    {

        private readonly FormValidator _fallbackValidator;

        public JsonStructureValidatorService()
        {
            _fallbackValidator = new FormValidator();
        }


        /* ===================== ENTRY POINT ===================== */

        public ValidationResult ValidateFormData(
            Dictionary<string, object?> formData,
            JsonSchemaDocument schema)
        {
            var result = new ValidationResult
            {
                IsValid = true,
                Errors = new Dictionary<string, string>()
            };

            if (schema.Properties == null)
                return result;

            // 🔹 Required fields (ROOT)
            ValidateRequired(
                formData,
                schema.Required,
                result);

            // 🔹 Property validation (ROOT)
            ValidateProperties(
                formData,
                schema.Properties,
                parentPath: string.Empty,
                result);

            // 🔹 additionalProperties
            if (schema.AdditionalProperties == false)
            {
                foreach (var key in formData.Keys)
                {
                    if (!schema.Properties.ContainsKey(key))
                    {
                        result.IsValid = false;
                        result.Errors[key] = $"Property '{key}' is not allowed";
                    }
                }
            }

            return result;
        }


        /* ===================== PROPERTY WALK ===================== */

        private void ValidateProperties(
            Dictionary<string, object?> formData,
            Dictionary<string, SchemaProperty> properties,
            string parentPath,
            ValidationResult result)
        {
            foreach (var (name, property) in properties)
            {
                var key = string.IsNullOrEmpty(parentPath)
                    ? name
                    : $"{parentPath}.{name}";

                if (!formData.TryGetValue(key, out var value))
                    continue;

                ValidateValue(key, value, property, result);
            }
        }

        /* ===================== VALUE VALIDATION ===================== */

        private void ValidateValue(
            string path,
            object? value,
            SchemaProperty schema,
            ValidationResult result)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return;

            // 🔹 Type
            if (!ValidateType(value, schema.Type))
            {
                AddError(result, path, $"Must be of type '{schema.Type}'");
                return;
            }

            // 🔹 Enum
            if (schema.Enum?.Count > 0 &&
                !schema.Enum.Any(e => e?.ToString() == value.ToString()))
            {
                AddError(
                    result,
                    path,
                    $"Must be one of: {string.Join(", ", schema.Enum)}");
            }

            // 🔹 String rules
            if (schema.Type == JsonSchemaTypeConstants.String &&
                value is string s)
            {
                ValidateString(s, schema, path, result);
            }

            // 🔹 Numeric rules
            if (JsonSchemaTypeConstants.IsNumericType(schema.Type) &&
                decimal.TryParse(value.ToString(), out var num))
            {
                ValidateNumber(num, schema, path, result);
            }

            // 🔹 Object recursion
            if (schema.Type == JsonSchemaTypeConstants.Object &&
                schema.Properties != null &&
                value is Dictionary<string, object?> nested)
            {
                ValidateRequired(nested, schema.Required, result);
                ValidateProperties(nested, schema.Properties, path, result);
            }
        }

        /* ===================== REQUIRED ===================== */

        private void ValidateRequired(
            Dictionary<string, object?> data,
            List<string>? required,
            ValidationResult result)
        {
            if (required == null) return;

            foreach (var field in required)
            {
                if (!data.ContainsKey(field) || data[field] == null)
                {
                    AddError(result, field, "Field is required");
                }
            }
        }

        /* ===================== STRING ===================== */

        private void ValidateString(
            string value,
            SchemaProperty schema,
            string path,
            ValidationResult result)
        {
            if (schema.MinLength.HasValue && value.Length < schema.MinLength)
                AddError(result, path, $"Minimum length is {schema.MinLength}");

            if (schema.MaxLength.HasValue && value.Length > schema.MaxLength)
                AddError(result, path, $"Maximum length is {schema.MaxLength}");

            if (!string.IsNullOrEmpty(schema.Pattern) &&
                !System.Text.RegularExpressions.Regex.IsMatch(value, schema.Pattern))
                AddError(result, path, "Invalid format");

            if (!string.IsNullOrEmpty(schema.Format))
                ValidateFormat(value, schema.Format, path, result);
        }

        /* ===================== NUMBER ===================== */

        private void ValidateNumber(
            decimal value,
            SchemaProperty schema,
            string path,
            ValidationResult result)
        {
            if (schema.Minimum.HasValue && value < schema.Minimum)
                AddError(result, path, $"Minimum value is {schema.Minimum}");

            if (schema.Maximum.HasValue && value > schema.Maximum)
                AddError(result, path, $"Maximum value is {schema.Maximum}");

            if (schema.ExclusiveMinimum.HasValue && value <= schema.ExclusiveMinimum)
                AddError(result, path, $"Must be greater than {schema.ExclusiveMinimum}");

            if (schema.ExclusiveMaximum.HasValue && value >= schema.ExclusiveMaximum)
                AddError(result, path, $"Must be less than {schema.ExclusiveMaximum}");
        }

        /* ===================== FORMAT ===================== */

        private void ValidateFormat(
            string value,
            string format,
            string path,
            ValidationResult result)
        {
            switch (format)
            {
                case JsonSchemaFormatConstants.Email:
                    if (!IsValidEmail(value))
                        AddError(result, path, "Invalid email address");
                    break;

                case JsonSchemaFormatConstants.Uri:
                case JsonSchemaFormatConstants.UriReference:
                    if (!Uri.TryCreate(value, UriKind.Absolute, out _))
                        AddError(result, path, "Invalid URL");
                    break;

                case JsonSchemaFormatConstants.Date:
                    if (!DateTime.TryParseExact(value, "yyyy-MM-dd", null,
                        System.Globalization.DateTimeStyles.None, out _))
                        AddError(result, path, "Invalid date (yyyy-MM-dd)");
                    break;

                case JsonSchemaFormatConstants.DateTime:
                    if (!DateTime.TryParse(value, out _))
                        AddError(result, path, "Invalid date-time");
                    break;
            }
        }

        /* ===================== TYPE ===================== */

        private static bool ValidateType(object value, string? type) =>
            type switch
            {
                JsonSchemaTypeConstants.String => value is string,
                JsonSchemaTypeConstants.Number => decimal.TryParse(value.ToString(), out _),
                JsonSchemaTypeConstants.Integer => int.TryParse(value.ToString(), out _),
                JsonSchemaTypeConstants.Boolean => value is bool || bool.TryParse(value.ToString(), out _),
                JsonSchemaTypeConstants.Object => value is Dictionary<string, object?>,
                JsonSchemaTypeConstants.Array => value is IEnumerable<object>,
                _ => true
            };

        private static bool IsValidEmail(string email)
        {
            try { return new System.Net.Mail.MailAddress(email).Address == email; }
            catch { return false; }
        }

        private static void AddError(
            ValidationResult result,
            string key,
            string message)
        {
            result.IsValid = false;
            result.Errors[key] = message;
        }








        /// <summary>
        /// Validates form data against a JSON Schema with comprehensive rule checking
        /// </summary>
        public ValidationResult ValidateFormDatas(Dictionary<string, object?> formData, Models.JsonSchema.SchemaProperty schema)
        {
            var result = new ValidationResult { IsValid = true, Errors = new() };

            if (schema == null || schema.Properties == null)
                return result;

            if (!JsonSchemaTypeConstants.IsValidType(schema.Type ?? JsonSchemaTypeConstants.Object))
            {
                result.IsValid = false;
                result.Errors["schema"] = $"Invalid schema type: {schema.Type}";
                return result;
            }

            // Check required fields
            if (schema.Required != null && schema.Required.Count > 0)
            {
                foreach (var requiredField in schema.Required)
                {
                    if (!formData.ContainsKey(requiredField) || formData[requiredField] == null)
                    {
                        result.IsValid = false;
                        result.Errors[requiredField] = $"{requiredField} is required";
                    }
                }
            }


            // Validate each property
            foreach (var (propertyName, propertySchema) in schema.Properties)
            {
                if (!formData.TryGetValue(propertyName, out var value))
                    continue;

                var propertyErrors = ValidateProperty(propertyName, value, propertySchema);
                if (propertyErrors.Count > 0)
                {
                    result.IsValid = false;
                    foreach (var error in propertyErrors)
                    {
                        result.Errors[propertyName] = error;
                    }
                }
            }

            // Check additional properties if not allowed
            if (schema.AdditionalProperties == false)
            {
                foreach (var key in formData.Keys)
                {
                    if (!schema.Properties.ContainsKey(key))
                    {
                        result.IsValid = false;
                        result.Errors[key] = $"Property '{key}' is not allowed";
                    }
                }
            }

            return result;
        }


        private List<string> ValidateProperty(string propertyName, object? value, Models.JsonSchema.SchemaProperty property)
        {
            var errors = new List<string>();

            if (value == null || string.Empty.Equals(value.ToString()))
                return errors;

            // Type validation
            if (!ValidateType(value, property.Type))
            {
                errors.Add($"{propertyName} must be of type {property.Type}");
                return errors;
            }

            // Format validation for strings
            if (property.Type == JsonSchemaTypeConstants.String && value is string strValue)
            {
                errors.AddRange(ValidateStringProperty(strValue, property));
            }

            // Numeric validation
            if (JsonSchemaTypeConstants.IsNumericType(property.Type) &&
                decimal.TryParse(value.ToString(), out var numValue))
            {
                errors.AddRange(ValidateNumericProperty(numValue, property));
            }

            // Enum validation
            if (property.Enum != null && property.Enum.Count > 0)
            {
                var enumValues = property.Enum.Select(e => e?.ToString() ?? "").ToList();
                if (!enumValues.Contains(value.ToString() ?? ""))
                {
                    errors.Add($"{propertyName} must be one of: {string.Join(", ", enumValues)}");
                }
            }

            return errors;
        }

        private List<string> ValidateStringProperty(string value, Models.JsonSchema.SchemaProperty property)
        {
            var errors = new List<string>();

            // MinLength validation
            if (property.MinLength.HasValue && value.Length < property.MinLength.Value)
            {
                errors.Add($"Must be at least {property.MinLength} characters long");
            }

            // MaxLength validation
            if (property.MaxLength.HasValue && value.Length > property.MaxLength.Value)
            {
                errors.Add($"Must be at most {property.MaxLength} characters long");
            }

            // Pattern validation
            if (!string.IsNullOrEmpty(property.Pattern))
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(value, property.Pattern))
                {
                    errors.Add($"Format is invalid");
                }
            }

            // Format validation
            if (!string.IsNullOrEmpty(property.Format))
            {
                errors.AddRange(ValidateFormat(value, property.Format));
            }

            return errors;
        }

        /// <summary>
        /// New method: Validates string formats using type-safe constants
        /// </summary>
        private List<string> ValidateFormat(string value, string format)
        {
            var errors = new List<string>();

            switch (format.ToLower())
            {
                case JsonSchemaFormatConstants.Email:
                    if (!IsValidEmail(value))
                        errors.Add("Must be a valid email address");
                    break;

                case JsonSchemaFormatConstants.Uri:
                case JsonSchemaFormatConstants.UriReference:
                    if (!Uri.TryCreate(value, UriKind.Absolute, out _))
                        errors.Add("Must be a valid URL");
                    break;

                case JsonSchemaFormatConstants.Hostname:
                    if (!IsValidHostname(value))
                        errors.Add("Must be a valid hostname");
                    break;

                case JsonSchemaFormatConstants.Ipv4:
                    if (!System.Net.IPAddress.TryParse(value, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                        errors.Add("Must be a valid IPv4 address");
                    break;

                case JsonSchemaFormatConstants.Ipv6:
                    if (!System.Net.IPAddress.TryParse(value, out var ipv6) || ipv6.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6)
                        errors.Add("Must be a valid IPv6 address");
                    break;

                case JsonSchemaFormatConstants.Date:
                    if (!DateTime.TryParseExact(value, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out _))
                        errors.Add("Must be a valid date (yyyy-MM-dd)");
                    break;

                case JsonSchemaFormatConstants.Time:
                    if (!DateTime.TryParseExact(value, "HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out _))
                        errors.Add("Must be a valid time (HH:mm:ss)");
                    break;

                case JsonSchemaFormatConstants.DateTime:
                    if (!DateTime.TryParse(value, out _))
                        errors.Add("Must be a valid date-time");
                    break;
            }

            return errors;
        }

        private List<string> ValidateNumericProperty(decimal value, Models.JsonSchema.SchemaProperty property)
        {
            var errors = new List<string>();

            if (property.Minimum.HasValue && value < property.Minimum.Value)
            {
                errors.Add($"Must be at least {property.Minimum}");
            }

            if (property.Maximum.HasValue && value > property.Maximum.Value)
            {
                errors.Add($"Must be at most {property.Maximum}");
            }

            if (property.ExclusiveMinimum.HasValue && value <= property.ExclusiveMinimum.Value)
            {
                errors.Add($"Must be greater than {property.ExclusiveMinimum}");
            }

            if (property.ExclusiveMaximum.HasValue && value >= property.ExclusiveMaximum.Value)
            {
                errors.Add($"Must be less than {property.ExclusiveMaximum}");
            }

            return errors;
        }

        //private bool ValidateType(object? value, string? expectedType)
        //{
        //    if (string.IsNullOrEmpty(expectedType))
        //        return true;

        //    return expectedType.ToLower() switch
        //    {
        //        JsonSchemaTypeConstants.String => value is string,
        //        JsonSchemaTypeConstants.Number => decimal.TryParse(value?.ToString(), out _),
        //        JsonSchemaTypeConstants.Integer => int.TryParse(value?.ToString(), out _),
        //        JsonSchemaTypeConstants.Boolean => value is bool || bool.TryParse(value?.ToString(), out _),
        //        JsonSchemaTypeConstants.Array => value is System.Collections.IEnumerable && value is not string,
        //        JsonSchemaTypeConstants.Object => value is JsonElement || value is Dictionary<string, object?>,
        //        JsonSchemaTypeConstants.Null => value == null,
        //        _ => true
        //    };
        //}

        //private bool IsValidEmail(string email)
        //{
        //    try
        //    {
        //        var addr = new System.Net.Mail.MailAddress(email);
        //        return addr.Address == email;
        //    }
        //    catch
        //    {
        //        return false;
        //    }
        //}

        /// <summary>
        /// New method: Validates hostname format
        /// </summary>
        private bool IsValidHostname(string hostname)
        {
            if (string.IsNullOrWhiteSpace(hostname) || hostname.Length > 255)
                return false;

            var parts = hostname.Split('.');
            foreach (var part in parts)
            {
                if (string.IsNullOrEmpty(part) || part.Length > 63)
                    return false;
                if (!System.Text.RegularExpressions.Regex.IsMatch(part, @"^[a-zA-Z0-9]([a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?$"))
                    return false;
            }
            return true;
        }
    }

    //public class JsonStructureValidatorService
    //{

    //    private readonly FormValidator _fallbackValidator;

    //    public JsonStructureValidatorService()
    //    {
    //        _fallbackValidator = new FormValidator();
    //    }

    //    /// <summary>
    //    /// Validates form data against a JSON Schema with comprehensive rule checking
    //    /// </summary>
    //    public ValidationResult ValidateFormData(Dictionary<string, object?> formData, Models.JsonSchema.SchemaProperty schema)
    //    {
    //        var result = new ValidationResult { IsValid = true, Errors = new() };

    //        if (schema == null || schema.Properties == null)
    //            return result;

    //        // Check required fields
    //        if (schema.Required != null && schema.Required.Count > 0)
    //        {
    //            foreach (var requiredField in schema.Required)
    //            {
    //                if (!formData.ContainsKey(requiredField) || formData[requiredField] == null)
    //                {
    //                    result.IsValid = false;
    //                    result.Errors[requiredField] = $"{requiredField} is required";
    //                }
    //            }
    //        }

    //        // Validate each property
    //        foreach (var (propertyName, propertySchema) in schema.Properties)
    //        {
    //            if (!formData.TryGetValue(propertyName, out var value))
    //                continue;

    //            var propertyErrors = ValidateProperty(propertyName, value, propertySchema);
    //            if (propertyErrors.Count > 0)
    //            {
    //                result.IsValid = false;
    //                foreach (var error in propertyErrors)
    //                {
    //                    result.Errors[propertyName] = error;
    //                }
    //            }
    //        }

    //        // Check additional properties if not allowed
    //        if (schema.AdditionalProperties == false)
    //        {
    //            foreach (var key in formData.Keys)
    //            {
    //                if (!schema.Properties.ContainsKey(key))
    //                {
    //                    result.IsValid = false;
    //                    result.Errors[key] = $"Property '{key}' is not allowed";
    //                }
    //            }
    //        }

    //        return result;
    //    }

    //    private List<string> ValidateProperty(string propertyName, object? value, Models.JsonSchema.SchemaProperty property)
    //    {
    //        var errors = new List<string>();

    //        if (value == null || string.Empty.Equals(value.ToString()))
    //            return errors;

    //        // Type validation
    //        if (!ValidateType(value, property.Type))
    //        {
    //            errors.Add($"{propertyName} must be of type {property.Type}");
    //            return errors;
    //        }

    //        // Format validation for strings
    //        if (property.Type == "string" && value is string strValue)
    //        {
    //            errors.AddRange(ValidateStringProperty(strValue, property));
    //        }

    //        // Numeric validation
    //        if ((property.Type == "number" || property.Type == "integer") &&
    //            decimal.TryParse(value.ToString(), out var numValue))
    //        {
    //            errors.AddRange(ValidateNumericProperty(numValue, property));
    //        }

    //        // Enum validation
    //        if (property.Enum != null && property.Enum.Count > 0)
    //        {
    //            var enumValues = property.Enum.Select(e => e?.ToString() ?? "").ToList();
    //            if (!enumValues.Contains(value.ToString() ?? ""))
    //            {
    //                errors.Add($"{propertyName} must be one of: {string.Join(", ", enumValues)}");
    //            }
    //        }

    //        return errors;
    //    }

    //    private List<string> ValidateStringProperty(string value, Models.JsonSchema.SchemaProperty property)
    //    {
    //        var errors = new List<string>();

    //        // MinLength validation
    //        if (property.MinLength.HasValue && value.Length < property.MinLength.Value)
    //        {
    //            errors.Add($"Must be at least {property.MinLength} characters long");
    //        }

    //        // MaxLength validation
    //        if (property.MaxLength.HasValue && value.Length > property.MaxLength.Value)
    //        {
    //            errors.Add($"Must be at most {property.MaxLength} characters long");
    //        }

    //        // Pattern validation
    //        if (!string.IsNullOrEmpty(property.Pattern))
    //        {
    //            if (!System.Text.RegularExpressions.Regex.IsMatch(value, property.Pattern))
    //            {
    //                errors.Add($"Format is invalid");
    //            }
    //        }

    //        // Format validation
    //        if (!string.IsNullOrEmpty(property.Format))
    //        {
    //            switch (property.Format.ToLower())
    //            {
    //                case "email":
    //                    if (!IsValidEmail(value))
    //                        errors.Add("Must be a valid email address");
    //                    break;
    //                case "uri":
    //                case "url":
    //                    if (!Uri.TryCreate(value, UriKind.Absolute, out _))
    //                        errors.Add("Must be a valid URL");
    //                    break;
    //                case "date":
    //                    if (!DateTime.TryParseExact(value, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out _))
    //                        errors.Add("Must be a valid date (yyyy-MM-dd)");
    //                    break;
    //                case "date-time":
    //                    if (!DateTime.TryParse(value, out _))
    //                        errors.Add("Must be a valid date-time");
    //                    break;
    //            }
    //        }

    //        return errors;
    //    }

    //    private List<string> ValidateNumericProperty(decimal value, Models.JsonSchema.SchemaProperty property)
    //    {
    //        var errors = new List<string>();

    //        if (property.Minimum.HasValue && value < property.Minimum.Value)
    //        {
    //            errors.Add($"Must be at least {property.Minimum}");
    //        }

    //        if (property.Maximum.HasValue && value > property.Maximum.Value)
    //        {
    //            errors.Add($"Must be at most {property.Maximum}");
    //        }

    //        if (property.ExclusiveMinimum.HasValue && value <= property.ExclusiveMinimum.Value)
    //        {
    //            errors.Add($"Must be greater than {property.ExclusiveMinimum}");
    //        }

    //        if (property.ExclusiveMaximum.HasValue && value >= property.ExclusiveMaximum.Value)
    //        {
    //            errors.Add($"Must be less than {property.ExclusiveMaximum}");
    //        }

    //        return errors;
    //    }

    //    private bool ValidateType(object? value, string? expectedType)
    //    {
    //        if (string.IsNullOrEmpty(expectedType))
    //            return true;

    //        return expectedType.ToLower() switch
    //        {
    //            "string" => value is string,
    //            "number" => decimal.TryParse(value?.ToString(), out _),
    //            "integer" => int.TryParse(value?.ToString(), out _),
    //            "boolean" => value is bool || bool.TryParse(value?.ToString(), out _),
    //            "array" => value is System.Collections.IEnumerable && value is not string,
    //            "object" => value is JsonElement || value is Dictionary<string, object?>,
    //            _ => true
    //        };
    //    }

    //    private bool IsValidEmail(string email)
    //    {
    //        try
    //        {
    //            var addr = new System.Net.Mail.MailAddress(email);
    //            return addr.Address == email;
    //        }
    //        catch
    //        {
    //            return false;
    //        }
    //    }
    //}

    /// <summary>
    /// Result of validation operation
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public Dictionary<string, string> Errors { get; set; } = new();
    }
}
