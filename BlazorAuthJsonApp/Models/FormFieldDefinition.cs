using BlazorAuthJsonApp.Services;
using System.Data;

namespace BlazorAuthJsonApp.Models
{
    public class FormFieldDefinition
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public FormFieldType Type { get; set; }
        public bool IsRequired { get; set; }
        public int? MinLength { get; set; }
        public int? MaxLength { get; set; }
        public decimal? Minimum { get; set; }
        public decimal? Maximum { get; set; }
        public string Pattern { get; set; }
        public string Format { get; set; }
        public List<string> Enum { get; set; }
        public object DefaultValue { get; set; }
        public bool IsReadOnly { get; set; }
        public bool WriteOnly { get; set; }
        public bool IsArray { get; set; }
        public List<FormFieldDefinition> NestedFields { get; set; }

        public FormFieldType? ArrayItemSchema { get; set; }
        public FormFieldType? ArrayItemType { get; set; }
        public int? MinItems { get; set; }
        public int? MaxItems { get; set; }
        public List<Rule> NestedRules { get; set; } = new List<Rule>();
    }

    public enum FormFieldType
    {
        Text,
        Email,
        Password,
        Phone,
        Url,
        Number,
        Integer,
        Date,
        DateTime,
        Time,
        Checkbox,
        Select,
        Radio,
        TextArea,
        Guid,
        Object,
        Array
    }

    public class Rule
    {
        public string RuleType { get; set; } = string.Empty;
        public object? Value { get; set; }
        public string? Message { get; set; }
    }
}

