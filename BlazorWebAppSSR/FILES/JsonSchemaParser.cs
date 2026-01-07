using BlazorWebApp.Models;
using BlazorWebApp.Models.JsonSchema;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazorWebApp.Services
{
    public class JsonSchemaParser
    {
        private readonly JsonSerializerOptions _jsonOptions;

        public JsonSchemaParser()
        {
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
        }

        /* ===================== PUBLIC API ===================== */

        public SchemaProperty ParseSchema(string schemaJson)
        {
            var schema = JsonSerializer.Deserialize<SchemaProperty>(schemaJson, _jsonOptions)
                ?? throw new InvalidOperationException("Failed to parse schema");
            return schema;
        }

        public List<FormField> GenerateFormFields(JsonSchemaDocument schema, string parentPath = "")
        {
            var fields = new List<FormField>();

            if (schema.Properties == null)
                return fields;


            return GenerateFieldsInternal(
                schema.Properties,
                schema.Required,
                parentPath: string.Empty);

            //foreach (var (propertyName, property) in schema.Properties)
            //{
            //    var field = CreateFormField(propertyName, property, parentPath, schema);
            //    fields.Add(field);
            //}

            //return fields;
        }

        /* ===================== INTERNAL PIPELINE ===================== */

        private List<FormField> GenerateFieldsInternal(
            Dictionary<string, SchemaProperty> properties,
            List<string>? required,
            string parentPath)
        {
            var fields = new List<FormField>();

            foreach (var (propertyName, property) in properties)
            {
                var field = CreateFormField(
                    propertyName,
                    property,
                    required,
                    parentPath);

                fields.Add(field);
            }

            return fields;
        }

        /* ===================== FIELD CREATION ===================== */

        private FormField CreateFormField(
           string name,
           SchemaProperty property,
           List<string>? required,
           string parentPath)
        {
            var fieldPath = string.IsNullOrEmpty(parentPath)
                ? name
                : $"{parentPath}.{name}";

            var field = new FormField
            {
                Name = fieldPath,
                Label = property.Title ?? ToTitleCase(name),
                Description = property.Description,
                IsRequired = required?.Contains(name) ?? false,
                DefaultValue = property.Default,
                Value = property.Default,
                MinLength = property.MinLength,
                MaxLength = property.MaxLength,
                Minimum = property.Minimum,
                Maximum = property.Maximum,
                Pattern = property.Pattern,
                Attributes = new Dictionary<string, object>()
            };

            field.FieldType = DetermineFieldType(property, field);

            /* ---------- ENUM / SELECT ---------- */
            if (property.Enum?.Count > 0)
            {
                field.AllowedValues = property.Enum
                    .Select(e => e?.ToString()!)
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .ToList();

                field.EnumValueType = property.Enum.First() switch
                {
                    int => typeof(int),
                    long => typeof(long),
                    decimal => typeof(decimal),
                    _ => typeof(string)
                };

                field.FieldType = FieldTypeConstants.Select;
            }

            /* ---------- NESTED OBJECT ---------- */
            if (property.Type == JsonSchemaTypeConstants.Object &&
                property.Properties != null)
            {
                field.NestedFields = GenerateFieldsInternal(
                    property.Properties,
                    property.Required,
                    fieldPath);
            }

            /* ---------- ARRAY ---------- */
            if (property.Type == JsonSchemaTypeConstants.Array &&
                property.Items != null)
            {
                field.ArrayItemType =
                    property.Items.Type ?? JsonSchemaTypeConstants.Object;

                if (property.Items.Properties != null)
                {
                    field.NestedFields = GenerateFieldsInternal(
                        property.Items.Properties,
                        property.Items.Required,
                        $"{fieldPath}[]");
                }
            }

            return field;
        }


        //private FormField CreateFormField(string name, SchemaProperty property, string parentPath, SchemaProperty parentSchema)
        //{
        //    var field = new FormField
        //    {
        //        Name = string.IsNullOrEmpty(parentPath) ? name : $"{parentPath}.{name}",
        //        Label = property.Title ?? ToTitleCase(name),
        //        Description = property.Description,
        //        IsRequired = parentSchema.IsRequired(name),
        //        DefaultValue = property.Default,
        //        Value = property.Default,
        //        MinLength = property.MinLength,
        //        MaxLength = property.MaxLength,
        //        Minimum = property.Minimum,
        //        Maximum = property.Maximum,
        //        Pattern = property.Pattern,
        //        Attributes = new Dictionary<string, object>()
        //    };

        //    field.FieldType = DetermineFieldType(property, field);

        //    // Handle enum/select
        //    if (property.Enum != null && property.Enum?.Count > 0)
        //    {
        //        field.AllowedValues = property.Enum
        //            .Select(e => e?.ToString() ?? string.Empty)
        //            .Where(e => !string.IsNullOrEmpty(e))
        //            .ToList();

        //        field.EnumValueType = property.Enum.First() switch
        //        {
        //            int => typeof(int),
        //            long => typeof(long),
        //            decimal => typeof(decimal),
        //            _ => typeof(string)
        //        };

        //        field.FieldType = FieldTypeConstants.Select;
        //    }
           

        //    // Handle nested objects
        //    if (property.Type == JsonSchemaTypeConstants.Object && property.Properties != null)
        //    {
        //        field.NestedFields = GenerateFormFields(property, field.Name);
        //    }

        //    // Handle arrays
        //    if (property.Type == JsonSchemaTypeConstants.Array && property.Items != null)
        //    {
        //        field.ArrayItemType = property.Items.Type ?? JsonSchemaTypeConstants.Object;
        //        if (property.Items.Properties != null)
        //        {
        //            field.NestedFields = GenerateFormFields(property.Items, $"{field.Name}[]");
        //        }
        //    }

        //    return field;
        //}

        /* ===================== FIELD TYPE MAPPING ===================== */

        private string DetermineFieldType(SchemaProperty property, FormField field)
        {
            if (string.IsNullOrEmpty(property.Type))
                return FieldTypeConstants.Text;

            if (property.Type == JsonSchemaTypeConstants.String &&
               IsPhonePattern(property.Pattern))
            {
                field.Attributes["inputmode"] = "numeric";
                return FieldTypeConstants.Text;
            }

            return property.Type switch
            {
                // String types with format mapping
                JsonSchemaTypeConstants.String => DetermineStringFieldType(property, field),

                // Numeric types
                JsonSchemaTypeConstants.Number => FieldTypeConstants.Number,
                JsonSchemaTypeConstants.Integer => FieldTypeConstants.Integer,

                // Boolean
                JsonSchemaTypeConstants.Boolean => FieldTypeConstants.Checkbox,

                // Complex types
                JsonSchemaTypeConstants.Array => FieldTypeConstants.Array,
                JsonSchemaTypeConstants.Object => FieldTypeConstants.Object,

                // Default fallback
                _ => FieldTypeConstants.Text
            };
        }

        /// <summary>
        /// Handles string-based field type determination with format mapping
        /// Includes pattern-based detection for phone numbers
        /// </summary>

        private string DetermineStringFieldType(SchemaProperty property, FormField field)
        {
            // 1️ ENUM → SELECT (highest priority)
            if (property.Enum != null && property.Enum.Count > 0)
                    return FieldTypeConstants.Select;

            // 2️ FORMAT-BASED MAPPING (JSON Schema standard)
            if (!string.IsNullOrWhiteSpace(property.Format))
            {
                return property.Format.ToLowerInvariant() switch
                {
                    JsonSchemaFormatConstants.Email
                        => FieldTypeConstants.Email,

                    JsonSchemaFormatConstants.Date
                        => FieldTypeConstants.Date,

                    JsonSchemaFormatConstants.Time
                        => FieldTypeConstants.Time,

                    JsonSchemaFormatConstants.DateTime
                        => FieldTypeConstants.DateTime,

                    JsonSchemaFormatConstants.Uri
                    or JsonSchemaFormatConstants.UriReference
                        => FieldTypeConstants.Url,

                    JsonSchemaFormatConstants.Hostname
                    or JsonSchemaFormatConstants.Ipv4
                    or JsonSchemaFormatConstants.Ipv6
                        => FieldTypeConstants.Text,

                    _ => FieldTypeConstants.Text
                };
            }

            // 3️ PATTERN-BASED PHONE DETECTION (REAL-WORLD SAFE)
            if (!string.IsNullOrWhiteSpace(property.Pattern) &&
                IsPhonePattern(property.Pattern))
            {
                // UI hint (mobile numeric keyboard)
                field.Attributes["inputmode"] = "numeric";

                return FieldTypeConstants.Text; // NOT tel
            }

            // 4️ DEFAULT FALLBACK
            return FieldTypeConstants.Text;
        }             

        /* ===================== PHONE DETECTION ===================== */

        /// <summary>
        /// Detects phone number regex patterns from JSON Schema.
        /// Examples:
        /// ^[0-9]{11}$
        /// ^[0-9]{10,15}$
        /// ^\+?[0-9\s\-()]{10,}$
        /// </summary>
        private bool IsPhonePattern(string? pattern)
        {
            if (string.IsNullOrWhiteSpace(pattern))
                return false;

            var indicators = new[]
            {
                "[0-9]{",
                "\\d{",
                "\\+?",
            };

            return indicators.Any(i => pattern.Contains(i)) &&
                   (pattern.Contains("10") ||
                    pattern.Contains("11") ||
                    pattern.Contains("12") ||
                    pattern.Contains("13") ||
                    pattern.Contains("14") ||
                    pattern.Contains("15"));
        }
      
        private string ToTitleCase(string input)
        {
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(
                System.Text.RegularExpressions.Regex.Replace(input, "(?<=[a-z])(?=[A-Z])", " ")
            );
        }
    }   
}
