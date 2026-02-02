using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Reflection;
using Microsoft.Extensions.Logging;

namespace BlazorAuthJsonApp.Services
{
    public interface ISchemaFormMapper
    {
        T MapToObject<T>(Dictionary<string, object> formData) where T : new();
        Dictionary<string, object> MapFromObject<T>(T obj);
        object MapToType(Dictionary<string, object> formData, Type targetType);
    }

    public class SchemaFormMapper : ISchemaFormMapper
    {
        private readonly ILogger<SchemaFormMapper> _logger;

        public SchemaFormMapper(ILogger<SchemaFormMapper> logger)
        {
            _logger = logger;
        }

        public T MapToObject<T>(Dictionary<string, object> formData) where T : new()
        {
            try
            {
                var json = JsonSerializer.Serialize(formData);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                return JsonSerializer.Deserialize<T>(json, options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to map form data to object of type {Type}", typeof(T).Name);
                throw;
            }
        }

        public Dictionary<string, object> MapFromObject<T>(T obj)
        {
            try
            {
                var json = JsonSerializer.Serialize(obj, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                return JsonSerializer.Deserialize<Dictionary<string, object>>(json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to map object to dictionary");
                throw;
            }
        }

        public object MapToType(Dictionary<string, object> formData, Type targetType)
        {
            try
            {
                var json = JsonSerializer.Serialize(formData);
                return JsonSerializer.Deserialize(json, targetType, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to map to type {Type}", targetType.Name);
                throw;
            }
        }
    }
}
