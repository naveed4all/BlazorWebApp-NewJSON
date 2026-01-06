using BlazorWebApp.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace BlazorWebApp.Services
{
    public class FormValidator
    {
        public List<string> ValidateField(FormField field, object? value)
        {
            var errors = new List<string>();

            // Required validation - check null or empty
            if (field.IsRequired && IsEmpty(value))
            {
                errors.Add($"{field.Label ?? field.Name} is required");
                return errors;
            }

            // Skip validation for empty optional fields
            if (IsEmpty(value))
                return errors;

            // Type-specific validation based on FieldType
            switch (field.FieldType?.ToLower())
            {
                case "text":
                    ValidateString(field, value as string, errors);
                    break;
                case "email":
                    ValidateEmail(field, value as string, errors);
                    break;
                case "password":
                    ValidatePassword(field, value as string, errors);
                    break;
                case "tel":
                    ValidatePhone(field, value as string, errors);
                    break;
                case "number":
                case "integer":
                    ValidateNumber(field, value, errors);
                    break;
                case "date":
                    ValidateDate(field, value, errors);
                    break;
                case "datetime":
                case "date-time":
                    ValidateDateTime(field, value, errors);
                    break;
                case "time":
                    ValidateTime(field, value, errors);
                    break;
                case "checkbox":
                    ValidateBoolean(field, value, errors);
                    break;
                case "url":
                    ValidateUrl(field, value as string, errors);
                    break;
                case "array":
                    ValidateArray(field, value, errors);
                    break;
                case "object":
                    ValidateObject(field, value, errors);
                    break;
            }

            return errors;
        }

        private void ValidateString(FormField field, string? value, List<string> errors)
        {
            if (string.IsNullOrEmpty(value))
                return;

            string trimmedValue = value.Trim();

            // Recheck after trimming for required fields
            if (field.IsRequired && string.IsNullOrEmpty(trimmedValue))
            {
                errors.Add($"{field.Label ?? field.Name} cannot be empty or contain only spaces");
                return;
            }

            // Check minimum length
            if (field.MinLength.HasValue && trimmedValue.Length < field.MinLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters (current: {trimmedValue.Length})");

            // Check maximum length
            if (field.MaxLength.HasValue && trimmedValue.Length > field.MaxLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters (current: {trimmedValue.Length})");

            // Check pattern/regex
            if (!string.IsNullOrEmpty(field.Pattern))
            {
                try
                {
                    if (!Regex.IsMatch(trimmedValue, field.Pattern))
                        errors.Add($"{field.Label ?? field.Name} format is invalid. Expected pattern: {field.Pattern}");
                }
                catch (RegexParseException ex)
                {
                    errors.Add($"Invalid regex pattern in field '{field.Name}': {ex.Message}");
                }
            }           
        }

        private void ValidateEmail(FormField field, string? value, List<string> errors)
        {
            if (string.IsNullOrEmpty(value))
                return;

            string trimmedValue = value.Trim();

            // Basic email validation using regex
            const string emailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";
            if (!Regex.IsMatch(trimmedValue, emailPattern))
            {
                errors.Add($"{field.Label ?? field.Name} must be a valid email address (e.g., user@example.com)");
                return;
            }

            // Check length constraints
            if (field.MinLength.HasValue && trimmedValue.Length < field.MinLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters");

            if (field.MaxLength.HasValue && trimmedValue.Length > field.MaxLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters");


            //// Basic email validation using regex
            //const string emailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";
            //if (!Regex.IsMatch(value, emailPattern))
            //{
            //    errors.Add($"{field.Label ?? field.Name} must be a valid email address (e.g., user@example.com)");
            //    return;
            //}

            //// Check length constraints
            //if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
            //    errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters");

            //if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
            //    errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters");
        }

        private void ValidatePassword(FormField field, string? value, List<string> errors)
        {
            if (string.IsNullOrEmpty(value))
                return;

            // Check minimum length
            if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters");

            if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters");

            // Check pattern for complexity requirements
            if (!string.IsNullOrEmpty(field.Pattern))
            {
                try
                {
                    if (!Regex.IsMatch(value, field.Pattern))
                    {
                        errors.Add($"{field.Label ?? field.Name} does not meet complexity requirements (must include uppercase, numbers, and special characters)");
                    }
                }
                catch (RegexParseException)
                {
                    errors.Add($"{field.Label ?? field.Name} pattern validation failed");
                }
            }
        }

        /// <summary>
        /// New method: Validates phone numbers based on pattern from JSON Schema
        /// Handles 11-digit phone numbers and supports pattern-based validation
        /// </summary>
        /// 

        private void ValidatePhone(FormField field, string? value, List<string> errors)
        {
            if (string.IsNullOrEmpty(value))
                return;

            string trimmedValue = value.Trim();

            // Remove any whitespace for validation
            string digitsOnly = Regex.Replace(trimmedValue, @"\s", "");

            // Check pattern if defined (e.g., ^[0-9]{11}$)
            if (!string.IsNullOrEmpty(field.Pattern))
            {
                try
                {
                    if (!Regex.IsMatch(digitsOnly, field.Pattern))
                    {
                        errors.Add($"{field.Label ?? field.Name} must match the phone pattern: {field.Pattern}");
                        return;
                    }
                }
                catch (RegexParseException ex)
                {
                    errors.Add($"Invalid phone pattern: {ex.Message}");
                    return;
                }
            }
            else
            {
                // Default validation: must contain only digits and be 10-15 digits long
                if (!Regex.IsMatch(digitsOnly, @"^\d{10,15}$"))
                {
                    errors.Add($"{field.Label ?? field.Name} must be a valid phone number (10-15 digits)");
                    return;
                }
            }

            // Check minimum length if specified
            if (field.MinLength.HasValue && digitsOnly.Length < field.MinLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} digits");

            // Check maximum length if specified
            if (field.MaxLength.HasValue && digitsOnly.Length > field.MaxLength.Value)
                errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} digits");
        }

        private void ValidateNumber(FormField field, object? value, List<string> errors)
        {
            if (value == null)
                return;

            string? valueStr = value.ToString();
            if (string.IsNullOrEmpty(valueStr))
                return;

            if (!decimal.TryParse(valueStr, out var numValue))
            {
                errors.Add($"{field.Label ?? field.Name} must be a valid number");
                return;
            }

            // Check minimum constraint
            if (field.Minimum.HasValue && numValue < field.Minimum.Value)
                errors.Add($"{field.Label ?? field.Name} must be at least {field.Minimum}");

            // Check maximum constraint
            if (field.Maximum.HasValue && numValue > field.Maximum.Value)
                errors.Add($"{field.Label ?? field.Name} must be at most {field.Maximum}");
        }

        private void ValidateDate(FormField field, object? value, List<string> errors)
        {
            if (value == null)
                return;

            string? valueStr = value.ToString();
            if (string.IsNullOrEmpty(valueStr))
                return;

            if (!DateTime.TryParse(valueStr, out _))
                errors.Add($"{field.Label ?? field.Name} must be a valid date (format: yyyy-MM-dd)");
        }

        private void ValidateDateTime(FormField field, object? value, List<string> errors)
        {
            if (value == null)
                return;

            string? valueStr = value.ToString();
            if (string.IsNullOrEmpty(valueStr))
                return;

            if (!DateTime.TryParse(valueStr, out _))
                errors.Add($"{field.Label ?? field.Name} must be a valid date and time");
        }

        private void ValidateTime(FormField field, object? value, List<string> errors)
        {
            if (value == null)
                return;

            string? valueStr = value.ToString();
            if (string.IsNullOrEmpty(valueStr))
                return;

            if (!TimeSpan.TryParse(valueStr, out _))
                errors.Add($"{field.Label ?? field.Name} must be a valid time (format: HH:mm:ss)");
        }

        private void ValidateBoolean(FormField field, object? value, List<string> errors)
        {
            if (value == null)
                return;

            if (!bool.TryParse(value.ToString(), out _))
                errors.Add($"{field.Label ?? field.Name} must be a valid boolean value");
        }

        private void ValidateUrl(FormField field, string? value, List<string> errors)
        {
            if (string.IsNullOrEmpty(value))
                return;

            if (!Uri.TryCreate(value, UriKind.Absolute, out _))
                errors.Add($"{field.Label ?? field.Name} must be a valid URL (e.g., https://example.com)");
        }

        private void ValidateArray(FormField field, object? value, List<string> errors)
        {
            // Arrays should have nested fields
            if (field.NestedFields == null || field.NestedFields.Count == 0)
                return;

            // Validate each nested field
            foreach (var nestedField in field.NestedFields)
            {
                var nestedErrors = ValidateField(nestedField, nestedField.Value);
                errors.AddRange(nestedErrors);
            }
        }

        private void ValidateObject(FormField field, object? value, List<string> errors)
        {
            // Objects should have nested fields
            if (field.NestedFields == null || field.NestedFields.Count == 0)
                return;

            // Validate each nested field
            foreach (var nestedField in field.NestedFields)
            {
                var nestedErrors = ValidateField(nestedField, nestedField.Value);
                errors.AddRange(nestedErrors);
            }
        }

        /// <summary>
        /// Checks if a value is empty (null or empty string)
        /// </summary>
        private bool IsEmpty(object? value)
        {
            if (value == null)
                return true;

            string valueStr = value.ToString()?.Trim() ?? "";
            return string.IsNullOrEmpty(valueStr);
        }

        /// <summary>
        /// Validates field-level constraints like minLength, maxLength, etc.
        /// </summary>
        public bool HasFieldConstraints(FormField field)
        {
            return field.MinLength.HasValue ||
                   field.MaxLength.HasValue ||
                   field.Minimum.HasValue ||
                   field.Maximum.HasValue ||
                   !string.IsNullOrEmpty(field.Pattern) ||
                   (field.AllowedValues?.Count ?? 0) > 0;
        }

        /// <summary>
        /// Gets a human-readable constraint description
        /// </summary>
        public string GetConstraintDescription(FormField field)
        {
            var constraints = new List<string>();

            if (field.MinLength.HasValue)
                constraints.Add($"min {field.MinLength} chars");

            if (field.MaxLength.HasValue)
                constraints.Add($"max {field.MaxLength} chars");

            if (field.Minimum.HasValue)
                constraints.Add($"min {field.Minimum}");

            if (field.Maximum.HasValue)
                constraints.Add($"max {field.Maximum}");

            if (!string.IsNullOrEmpty(field.Pattern))
                constraints.Add($"pattern: {field.Pattern}");

            return string.Join(" | ", constraints);
        }

        private string GetPatternErrorMessage(FormField field, string value)
        {
            string fieldName = field.Label ?? field.Name;

            // Phone pattern detection
            if (field.Pattern.Contains("[0-9]") && (fieldName.ToLower().Contains("phone") || field.Name.ToLower().Contains("phone")))
            {
                return $"{fieldName} must contain only digits and match pattern: {field.Pattern}";
            }

            // Email pattern
            if (field.Pattern.Contains("@"))
            {
                return $"{fieldName} format is invalid. Expected format: user@example.com";
            }

            // Password pattern
            if (fieldName.ToLower().Contains("password"))
            {
                return $"{fieldName} does not meet requirements. Expected pattern: {field.Pattern}";
            }

            // Generic message
            return $"{fieldName} format is invalid. Expected pattern: {field.Pattern}";
        }
    }


    //public class FormValidator
    //{
    //    public List<string> ValidateField(FormField field, object? value)
    //    {
    //        var errors = new List<string>();

    //        // Required validation - check null or empty
    //        if (field.IsRequired && IsEmpty(value))
    //        {
    //            errors.Add($"{field.Label ?? field.Name} is required");
    //            return errors;
    //        }

    //        // Skip validation for empty optional fields
    //        if (IsEmpty(value))
    //            return errors;

    //        // Type-specific validation based on FieldType
    //        switch (field.FieldType?.ToLower())
    //        {
    //            case "text":
    //                ValidateString(field, value as string, errors);
    //                break;
    //            case "email":
    //                ValidateEmail(field, value as string, errors);
    //                break;
    //            case "password":
    //                ValidatePassword(field, value as string, errors);
    //                break;
    //            case "number":
    //            case "integer":
    //                ValidateNumber(field, value, errors);
    //                break;
    //            case "date":
    //                ValidateDate(field, value, errors);
    //                break;
    //            case "datetime":
    //            case "date-time":
    //                ValidateDateTime(field, value, errors);
    //                break;
    //            case "time":
    //                ValidateTime(field, value, errors);
    //                break;
    //            case "checkbox":
    //                ValidateBoolean(field, value, errors);
    //                break;
    //            case "url":
    //                ValidateUrl(field, value as string, errors);
    //                break;
    //            case "array":
    //                ValidateArray(field, value, errors);
    //                break;
    //            case "object":
    //                ValidateObject(field, value, errors);
    //                break;
    //        }

    //        return errors;
    //    }

    //    private void ValidateString(FormField field, string? value, List<string> errors)
    //    {
    //        if (string.IsNullOrEmpty(value))
    //            return;

    //        // Check minimum length
    //        if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters (current: {value.Length})");

    //        // Check maximum length
    //        if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters (current: {value.Length})");

    //        // Check pattern/regex
    //        if (!string.IsNullOrEmpty(field.Pattern))
    //        {
    //            try
    //            {
    //                if (!Regex.IsMatch(value, field.Pattern))
    //                    errors.Add($"{field.Label ?? field.Name} format is invalid. Expected pattern: {field.Pattern}");
    //            }
    //            catch (RegexParseException ex)
    //            {
    //                errors.Add($"Invalid regex pattern in field '{field.Name}': {ex.Message}");
    //            }
    //        }
    //    }

    //    private void ValidateEmail(FormField field, string? value, List<string> errors)
    //    {
    //        if (string.IsNullOrEmpty(value))
    //            return;

    //        // Basic email validation using regex
    //        const string emailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";
    //        if (!Regex.IsMatch(value, emailPattern))
    //        {
    //            errors.Add($"{field.Label ?? field.Name} must be a valid email address (e.g., user@example.com)");
    //            return;
    //        }

    //        // Check length constraints
    //        if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters");

    //        if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters");
    //    }

    //    private void ValidatePassword(FormField field, string? value, List<string> errors)
    //    {
    //        if (string.IsNullOrEmpty(value))
    //            return;

    //        // Check minimum length
    //        if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at least {field.MinLength} characters");

    //        if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at most {field.MaxLength} characters");

    //        // Check pattern for complexity requirements
    //        if (!string.IsNullOrEmpty(field.Pattern))
    //        {
    //            try
    //            {
    //                if (!Regex.IsMatch(value, field.Pattern))
    //                {
    //                    errors.Add($"{field.Label ?? field.Name} does not meet complexity requirements (must include uppercase, numbers, and special characters)");
    //                }
    //            }
    //            catch (RegexParseException)
    //            {
    //                errors.Add($"{field.Label ?? field.Name} pattern validation failed");
    //            }
    //        }
    //    }

    //    private void ValidateNumber(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        string? valueStr = value.ToString();
    //        if (string.IsNullOrEmpty(valueStr))
    //            return;

    //        if (!decimal.TryParse(valueStr, out var numValue))
    //        {
    //            errors.Add($"{field.Label ?? field.Name} must be a valid number");
    //            return;
    //        }

    //        // Check minimum constraint
    //        if (field.Minimum.HasValue && numValue < field.Minimum.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at least {field.Minimum}");

    //        // Check maximum constraint
    //        if (field.Maximum.HasValue && numValue > field.Maximum.Value)
    //            errors.Add($"{field.Label ?? field.Name} must be at most {field.Maximum}");
    //    }

    //    private void ValidateDate(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        string? valueStr = value.ToString();
    //        if (string.IsNullOrEmpty(valueStr))
    //            return;

    //        if (!DateTime.TryParse(valueStr, out _))
    //            errors.Add($"{field.Label ?? field.Name} must be a valid date (format: yyyy-MM-dd)");
    //    }

    //    private void ValidateDateTime(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        string? valueStr = value.ToString();
    //        if (string.IsNullOrEmpty(valueStr))
    //            return;

    //        if (!DateTime.TryParse(valueStr, out _))
    //            errors.Add($"{field.Label ?? field.Name} must be a valid date and time");
    //    }

    //    private void ValidateTime(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        string? valueStr = value.ToString();
    //        if (string.IsNullOrEmpty(valueStr))
    //            return;

    //        if (!TimeSpan.TryParse(valueStr, out _))
    //            errors.Add($"{field.Label ?? field.Name} must be a valid time (format: HH:mm:ss)");
    //    }

    //    private void ValidateBoolean(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        if (!bool.TryParse(value.ToString(), out _))
    //            errors.Add($"{field.Label ?? field.Name} must be a valid boolean value");
    //    }

    //    private void ValidateUrl(FormField field, string? value, List<string> errors)
    //    {
    //        if (string.IsNullOrEmpty(value))
    //            return;

    //        if (!Uri.TryCreate(value, UriKind.Absolute, out _))
    //            errors.Add($"{field.Label ?? field.Name} must be a valid URL (e.g., https://example.com)");
    //    }

    //    private void ValidateArray(FormField field, object? value, List<string> errors)
    //    {
    //        // Arrays should have nested fields
    //        if (field.NestedFields == null || field.NestedFields.Count == 0)
    //            return;

    //        // Validate each nested field
    //        foreach (var nestedField in field.NestedFields)
    //        {
    //            var nestedErrors = ValidateField(nestedField, nestedField.Value);
    //            errors.AddRange(nestedErrors);
    //        }
    //    }

    //    private void ValidateObject(FormField field, object? value, List<string> errors)
    //    {
    //        // Objects should have nested fields
    //        if (field.NestedFields == null || field.NestedFields.Count == 0)
    //            return;

    //        // Validate each nested field
    //        foreach (var nestedField in field.NestedFields)
    //        {
    //            var nestedErrors = ValidateField(nestedField, nestedField.Value);
    //            errors.AddRange(nestedErrors);
    //        }
    //    }

    //    /// <summary>
    //    /// Checks if a value is empty (null or empty string)
    //    /// </summary>
    //    private bool IsEmpty(object? value)
    //    {
    //        if (value == null)
    //            return true;

    //        string valueStr = value.ToString()?.Trim() ?? "";
    //        return string.IsNullOrEmpty(valueStr);
    //    }

    //    /// <summary>
    //    /// Validates field-level constraints like minLength, maxLength, etc.
    //    /// </summary>
    //    public bool HasFieldConstraints(FormField field)
    //    {
    //        return field.MinLength.HasValue ||
    //               field.MaxLength.HasValue ||
    //               field.Minimum.HasValue ||
    //               field.Maximum.HasValue ||
    //               !string.IsNullOrEmpty(field.Pattern) ||
    //               (field.AllowedValues?.Count ?? 0) > 0;
    //    }

    //    /// <summary>
    //    /// Gets a human-readable constraint description
    //    /// </summary>
    //    public string GetConstraintDescription(FormField field)
    //    {
    //        var constraints = new List<string>();

    //        if (field.MinLength.HasValue)
    //            constraints.Add($"min {field.MinLength} chars");

    //        if (field.MaxLength.HasValue)
    //            constraints.Add($"max {field.MaxLength} chars");

    //        if (field.Minimum.HasValue)
    //            constraints.Add($"min {field.Minimum}");

    //        if (field.Maximum.HasValue)
    //            constraints.Add($"max {field.Maximum}");

    //        if (!string.IsNullOrEmpty(field.Pattern))
    //            constraints.Add($"pattern: {field.Pattern}");

    //        return string.Join(" | ", constraints);
    //    }
    //}

    //public class FormValidator
    //{
    //    public List<string> ValidateField(FormField field, object? value)
    //    {
    //        var errors = new List<string>();

    //        // Required validation
    //        if (field.IsRequired && IsEmpty(value))
    //        {
    //            errors.Add($"{field.Label} is required");
    //            return errors;
    //        }

    //        if (IsEmpty(value))
    //            return errors;

    //        // Type-specific validation
    //        switch (field.FieldType)
    //        {
    //            case "text":
    //                ValidateString(field, value as string, errors);
    //                break;
    //            case "email":
    //                ValidateEmail(field, value as string, errors);
    //                break;
    //            case "number":
    //                ValidateNumber(field, value, errors);
    //                break;
    //            case "date":
    //            case "datetime":
    //                ValidateDate(field, value, errors);
    //                break;
    //            case "checkbox":
    //                ValidateBoolean(field, value, errors);
    //                break;
    //            case "url":
    //                ValidateUrl(field, value as string, errors);
    //                break;
    //        }

    //        return errors;
    //    }

    //    private void ValidateString(FormField field, string? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
    //            errors.Add($"{field.Label} must be at least {field.MinLength} characters");

    //        if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
    //            errors.Add($"{field.Label} must be at most {field.MaxLength} characters");

    //        if (!string.IsNullOrEmpty(field.Pattern) && !Regex.IsMatch(value, field.Pattern))
    //            errors.Add($"{field.Label} format is invalid");
    //    }

    //    private void ValidateEmail(FormField field, string? value, List<string> errors)
    //    {
    //        if (string.IsNullOrEmpty(value))
    //            return;

    //        try
    //        {
    //            new EmailAddressAttribute().Validate(value, value);
    //        }
    //        catch
    //        {
    //            errors.Add($"{field.Label} must be a valid email address");
    //        }
    //    }

    //    private void ValidateNumber(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        if (!decimal.TryParse(value.ToString(), out var numValue))
    //        {
    //            errors.Add($"{field.Label} must be a valid number");
    //            return;
    //        }

    //        if (field.Minimum.HasValue && numValue < field.Minimum.Value)
    //            errors.Add($"{field.Label} must be at least {field.Minimum}");

    //        if (field.Maximum.HasValue && numValue > field.Maximum.Value)
    //            errors.Add($"{field.Label} must be at most {field.Maximum}");
    //    }

    //    private void ValidateDate(FormField field, object? value, List<string> errors)
    //    {
    //        if (value == null)
    //            return;

    //        if (!DateTime.TryParse(value.ToString(), out _))
    //            errors.Add($"{field.Label} must be a valid date");
    //    }

    //    private void ValidateBoolean(FormField field, object? value, List<string> errors)
    //    {
    //        if (!bool.TryParse(value?.ToString(), out _))
    //            errors.Add($"{field.Label} must be a valid boolean");
    //    }

    //    private void ValidateUrl(FormField field, string? value, List<string> errors)
    //    {
    //        if (string.IsNullOrEmpty(value))
    //            return;

    //        if (!Uri.TryCreate(value, UriKind.Absolute, out _))
    //            errors.Add($"{field.Label} must be a valid URL");
    //    }

    //    private bool IsEmpty(object? value) => value == null || string.Empty.Equals(value.ToString());
    //}
}
