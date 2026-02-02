namespace BlazorAuthJsonApp.Services.Interfaces
{
    public interface ISchemaFormMapper
    {
        T MapToObject<T>(Dictionary<string, object> formData) where T : new();
        Dictionary<string, object> MapFromObject<T>(T obj);
        object MapToType(Dictionary<string, object> formData, Type targetType);

        Dictionary<string, object> FlattenFormData(Dictionary<string, object> formData);
        Dictionary<string, object> UnflattenFormData(Dictionary<string, object> flatData);
    }
}
