namespace BlazorWebApp.Models
{
    public class FormField
    {
        public string Name { get; set; } = string.Empty;
        public string? Label { get; set; }
        public string? Description { get; set; }
        public string FieldType { get; set; } = "text";
        public object? Value { get; set; }
        //public string? Value { get; set; }
        public object? DefaultValue { get; set; }
        public bool IsRequired { get; set; }
        public bool IsReadOnly { get; set; }
        public string? Placeholder { get; set; }

        // Validation
        public int? MinLength { get; set; }
        public int? MaxLength { get; set; }
        public decimal? Minimum { get; set; }
        public decimal? Maximum { get; set; }
        public string? Pattern { get; set; }
        public List<string>? AllowedValues { get; set; }

        // Nested/Complex
        public List<FormField>? NestedFields { get; set; }
        public string? ArrayItemType { get; set; }

        // Metadata
        public Dictionary<string, object>? Attributes { get; set; }
        public Dictionary<string, object>? Options { get; set; }
        public string? ValidationMessage { get; set; }

        // Validation state
        public bool IsValidated { get; set; }
        public bool IsValid { get; set; } = false;
        public bool HasBeenValidated { get; set; } = false;

        public bool IsDirty { get; set; } = false;
        public object? LastValidationValue { get; set; }

        public string? DependsOn { get; set; }
        public string? DependencyCondition { get; set; }

        public Type? EnumValueType { get; set; }

    }

    public class DynamicFormModel
    {
        public Dictionary<string, string?> Values { get; set; } = new();
    }
}