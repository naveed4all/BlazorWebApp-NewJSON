using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Reflection;
using Microsoft.Extensions.Logging;
using BlazorAuthJsonApp.Services.Interfaces;

namespace BlazorAuthJsonApp.Services
{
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
                return JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();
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

        public Dictionary<string, object> FlattenFormData(Dictionary<string, object> formData)
        {
            var flatData = new Dictionary<string, object>();
            Flatten(formData, string.Empty, flatData);
            return flatData;
        }

        public Dictionary<string, object> UnflattenFormData(Dictionary<string, object> flatData)
        {
            var result = new Dictionary<string, object>();

            foreach (var kvp in flatData)
            {
                var keys = kvp.Key.Split('.');
                var current = result;

                for (int i = 0; i < keys.Length - 1; i++)
                {
                    if (!current.ContainsKey(keys[i]))
                    {
                        current[keys[i]] = new Dictionary<string, object>();
                    }

                    if (current[keys[i]] is Dictionary<string, object> dict)
                    {
                        current = dict;
                    }
                    else
                    {
                        // Handle arrays or other types
                        break;
                    }
                }

                current[keys[^1]] = kvp.Value;
            }

            return result;
        }

        private void Flatten(Dictionary<string, object> dict, string prefix, Dictionary<string, object> flatData)
        {
            foreach (var kvp in dict)
            {
                var key = string.IsNullOrEmpty(prefix) ? kvp.Key : $"{prefix}.{kvp.Key}";

                if (kvp.Value is Dictionary<string, object> nestedDict)
                {
                    Flatten(nestedDict, key, flatData);
                }
                else if (kvp.Value is List<object> list)
                {
                    // Handle arrays
                    for (int i = 0; i < list.Count; i++)
                    {
                        var itemKey = $"{key}[{i}]";
                        if (list[i] is Dictionary<string, object> itemDict)
                        {
                            Flatten(itemDict, itemKey, flatData);
                        }
                        else
                        {
                            flatData[itemKey] = list[i];
                        }
                    }
                }
                else
                {
                    flatData[key] = kvp.Value;
                }
            }
        }

    }
}
