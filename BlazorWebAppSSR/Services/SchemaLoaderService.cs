using BlazorWebApp.Models.JsonSchema;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazorWebApp.Services
{
    public class SchemaLoaderService
    {
        private readonly string _schemasDirectory;
        private readonly JsonSerializerOptions _jsonOptions;
        // private readonly Dictionary<string, SchemaProperty> _schemaCache = new();
        private readonly ConcurrentDictionary<string, JsonSchemaDocument> _schemaCache = new();

        public SchemaLoaderService(IWebHostEnvironment env)
        {
            _schemasDirectory = Path.Combine(env.ContentRootPath, "Schemas");
            //  _schemasDirectory = Path.Combine(env.ContentRootPath, "Schemas", "registerschema");

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = true
            };

            // Create directory if it doesn't exist
            if (!Directory.Exists(_schemasDirectory))
            {
                Directory.CreateDirectory(_schemasDirectory);
            }
        }

        //  public async Task<SchemaProperty?> LoadSchemaAsync(string schemaName)
        public async Task<JsonSchemaDocument?> LoadSchemaAsync(string category, string schemaName)
        {
            // Validate schema name to prevent directory traversal
            if (string.IsNullOrWhiteSpace(schemaName) || schemaName.Contains("..") || schemaName.Contains("/") || schemaName.Contains("\\"))
            {
                return null;
            }

            ValidateInput(category, schemaName);

            var cacheKey = $"{category}/{schemaName}";

            // Check cache first
            if (_schemaCache.TryGetValue(schemaName, out var cached))
                return cached;

            var schemaPath = Path.Combine(_schemasDirectory, $"{category}/{schemaName}.json");

            if (!File.Exists(schemaPath))
                return null;

            try
            {
                var json = await File.ReadAllTextAsync(schemaPath);
                using var doc = JsonDocument.Parse(json);
                //ValidateJsonStructure(json, schemaName);
                // var schema = JsonSerializer.Deserialize<SchemaProperty>(json, _jsonOptions);
                var schema = JsonSerializer.Deserialize<JsonSchemaDocument>(json, _jsonOptions)
                    ?? throw new InvalidOperationException("Schema deserialization failed");

                ValidateSchema(schema, cacheKey);

                if (schema != null)
                {
                    _schemaCache[schemaName] = schema;
                }

                return schema;
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                $"Failed to parse schema '{schemaName}': {ex.Message} (Line {ex.LineNumber}, Position {ex.BytePositionInLine}). " +
                $"Please check the JSON syntax for missing commas, quotes, or braces.", ex);
            }
            catch (NotSupportedException ex)
            {
                throw new InvalidOperationException($"Schema '{schemaName}' has unsupported structure: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Unexpected error loading schema '{schemaName}': {ex.Message}", ex);
            }
        }


        public async Task<List<string>> GetSchemasAsync(string category)
        {
            ValidateSegment(category);

            var dir = Path.Combine(_schemasDirectory, category);
            if (!Directory.Exists(dir))
                return new();

            return Directory
                .GetFiles(dir, "*.json")
                .Select(f => Path.GetFileNameWithoutExtension(f))
                .OrderBy(x => x)
                .ToList();
        }

        public void ClearCache() => _schemaCache.Clear();

        public void ClearSchema(string category, string schemaName)
        {
            _schemaCache.TryRemove($"{category}/{schemaName}", out _);
        }

        // ----------------- PRIVATE -----------------

        private static void ValidateInput(string category, string schema)
        {
            ValidateSegment(category);
            ValidateSegment(schema);
        }

        private static void ValidateSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                value.Contains("..") ||
                value.Contains("/") ||
                value.Contains("\\"))
                throw new ArgumentException("Invalid schema identifier");
        }

        private static void ValidateSchema(JsonSchemaDocument schema, string name)
        {
            if (schema.Type != "object")
                throw new InvalidOperationException($"Schema '{name}' root must be an object");

            if (schema.Properties.Count == 0)
                throw new InvalidOperationException($"Schema '{name}' has no properties");

            foreach (var req in schema.Required)
            {
                if (!schema.Properties.ContainsKey(req))
                    throw new InvalidOperationException(
                        $"Required property '{req}' not found in schema '{name}'");
            }
        }

        public async Task SaveSchemaAsync(
    string category,
    string schemaName,
    JsonSchemaDocument schema)
        {
            ValidateSegment(category);
            ValidateSegment(schemaName);

            ValidateSchema(schema, $"{category}/{schemaName}");

            var categoryDir = Path.Combine(_schemasDirectory, category);
            Directory.CreateDirectory(categoryDir);

            var schemaPath = Path.Combine(categoryDir, $"{schemaName}.json");

            var json = JsonSerializer.Serialize(schema, _jsonOptions);

            // Validate JSON before writing (guarantees valid file)          
            using var doc = JsonDocument.Parse(json);

            await File.WriteAllTextAsync(schemaPath, json);

            // Remove from cache
            _schemaCache.TryRemove($"{category}/{schemaName}", out _);
        }




        //private void ValidateJsonStructure(string json, string schemaName)
        //{
        //    if (string.IsNullOrWhiteSpace(json))
        //        throw new JsonException("Schema file is empty");

        //    json = json.Trim();

        //    if (!json.StartsWith("{") || !json.EndsWith("}"))
        //        throw new JsonException("Schema must be a valid JSON object starting with '{' and ending with '}'");

        //    // Quick check for common syntax errors
        //    int braceCount = 0;
        //    int bracketCount = 0;
        //    bool inString = false;
        //    bool escaped = false;

        //    for (int i = 0; i < json.Length; i++)
        //    {
        //        char c = json[i];

        //        if (escaped)
        //        {
        //            escaped = false;
        //            continue;
        //        }

        //        if (c == '\\')
        //        {
        //            escaped = true;
        //            continue;
        //        }

        //        if (c == '"')
        //        {
        //            inString = !inString;
        //            continue;
        //        }

        //        if (inString) continue;

        //        switch (c)
        //        {
        //            case '{': braceCount++; break;
        //            case '}': braceCount--; break;
        //            case '[': bracketCount++; break;
        //            case ']': bracketCount--; break;
        //        }

        //        if (braceCount < 0 || bracketCount < 0)
        //            throw new JsonException("Mismatched braces or brackets in JSON");
        //    }

        //    if (braceCount != 0)
        //        throw new JsonException("Mismatched braces - ensure all '{' are closed with '}'");
        //    if (bracketCount != 0)
        //        throw new JsonException("Mismatched brackets - ensure all '[' are closed with ']'");
        //}


        //public async Task<List<string>> GetAvailableSchemasAsync()
        //{
        //    var files = Directory.GetFiles(_schemasDirectory, "*.json");
        //    return files
        //        .Select(f => Path.GetFileNameWithoutExtension(f))
        //        .OrderBy(n => n)
        //        .ToList();
        //}

        //public async Task SaveSchemaAsync(string schemaName, SchemaProperty schema)
        //{
        //    var schemaPath = Path.Combine(_schemasDirectory, $"{schemaName}.json");
        //    var json = JsonSerializer.Serialize(schema, _jsonOptions);
        //    await File.WriteAllTextAsync(schemaPath, json);

        //    // Clear cache for this schema
        //    _schemaCache.TryRemove(schemaName);
        //}



        //public void ClearCache()
        //{
        //    _schemaCache.Clear();
        //}

        //public void ClearSchemaCache(string schemaName)
        //{
        //    _schemaCache.Remove(schemaName);
        //}
    }
}
