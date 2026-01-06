namespace BlazorWebAppSSR.Helper
{
    public class ModelProperty
    {
        public string PropertyName { get; set; } = string.Empty;
        public string ColumnName { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public bool IsPrimaryKey { get; set; }
        public int MaxLength { get; set; }
        public bool HasDefaultValue { get; set; }
    }
}
