namespace BlazorWebAppSSR.Helper
{
    public class ModelGenerationRequest
    {
        public string ClassName { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;
        public string Schema { get; set; } = "_wt_iam";
        public List<ModelProperty> Properties { get; set; } = new();
        public bool AutoApplyMigration { get; set; } = true;
    }
}
