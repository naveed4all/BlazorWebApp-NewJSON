using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using BlazorAuthJsonApp.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NJsonSchema;
using NJsonSchema.CodeGeneration.CSharp;

namespace BlazorAuthJsonApp.Services.Interfaces
{
    public interface IJsonSchemaService
    {
        Task<JsonSchema> LoadSchemaAsync(string schemaPath);
        Task<JsonSchema> LoadSchemaFromStringAsync(string schemaJson);
        Task<List<FormFieldDefinition>> ParseSchemaToFormFieldsAsync(JsonSchema schema, string? basePath = null);
        Task<string> GenerateCSharpDtoAsync(JsonSchema schema, string className);
        Task<Type> GenerateDynamicTypeAsync(JsonSchema schema, string typeName);
        Task<bool> ValidateJsonAgainstSchemaAsync(string json, JsonSchema schema);
        Dictionary<string, object> CreateDynamicObjectFromSchema(JsonSchema schema);

        Task<JsonSchema> GetSchemaForEndpointAsync(string endpoint, string operation = "POST");
        Task<FormFieldDefinition> GetFieldDefinitionAsync(string schemaPath, string fieldPath);
        Task<List<FormFieldDefinition>> GetEnumOptionsAsync(string enumSchemaPath);
    }    
}
    
    
