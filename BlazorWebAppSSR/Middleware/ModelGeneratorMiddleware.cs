using System.Reflection;
using System.Text;
using BlazorWebAppSSR.Data;
using BlazorWebAppSSR.Helper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

public class ModelGeneratorMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ModelGeneratorMiddleware> _logger;

    public ModelGeneratorMiddleware(RequestDelegate next, ILogger<ModelGeneratorMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/generate-model") &&
            context.Request.Method == "POST")
        {
            await GenerateModelClass(context);
        }
        else
        {
            await _next(context);
        }
    }

    private async Task GenerateModelClass(HttpContext context)
    {
        try
        {
            var modelRequest = await context.Request.ReadFromJsonAsync<ModelGenerationRequest>();
            if (modelRequest == null)
            {
                context.Response.StatusCode = 400;
                return;
            }

            var sb = new StringBuilder();

            // Generate class header
            sb.AppendLine($"[Table(\"{modelRequest.TableName.ToLower()}\", Schema = \"{modelRequest.Schema}\")]");
            sb.AppendLine($"public class {modelRequest.ClassName} : BaseEntity");
            sb.AppendLine("{");

            // Generate properties based on schema
            foreach (var prop in modelRequest.Properties)
            {
                // Add Key attribute for primary key
                if (prop.IsPrimaryKey)
                {
                    sb.AppendLine("    [Key]");
                    sb.AppendLine($"    [Column(\"{prop.ColumnName}\")]");
                }
                else
                {
                    // Add validation attributes
                    if (prop.IsRequired)
                        sb.AppendLine("    [Required]");

                    if (prop.MaxLength > 0)
                        sb.AppendLine($"    [MaxLength({prop.MaxLength})]");

                    if (!string.IsNullOrEmpty(prop.DataType))
                    {
                        var dataTypeAttr = GetDataTypeAttribute(prop.DataType);
                        if (!string.IsNullOrEmpty(dataTypeAttr))
                            sb.AppendLine($"    [{dataTypeAttr}]");
                    }

                    sb.AppendLine($"    [Column(\"{prop.ColumnName}\")]");
                }

                // Generate property
                sb.AppendLine($"    public {GetCSharpType(prop)} {prop.PropertyName} {{ get; set; }}");

                if (prop.HasDefaultValue)
                    sb.AppendLine($"        = {GetDefaultValue(prop)};");

                sb.AppendLine();
            }

            sb.AppendLine("}");

            // Save to file
            var directory = Path.Combine(Directory.GetCurrentDirectory(), "Models", "Generated");
            Directory.CreateDirectory(directory);
            var filePath = Path.Combine(directory, $"{modelRequest.ClassName}.cs");
            await File.WriteAllTextAsync(filePath, sb.ToString());

            // Apply migrations if needed
            if (modelRequest.AutoApplyMigration)
            {
                await ApplyMigration(context.RequestServices, modelRequest);
            }

            await context.Response.WriteAsJsonAsync(new
            {
                success = true,
                filePath,
                className = modelRequest.ClassName
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating model");
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
    }

    private async Task ApplyMigration(IServiceProvider services, ModelGenerationRequest request)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Ensure database is created and migration is applied
        await dbContext.Database.EnsureCreatedAsync();
    }

    private string GetCSharpType(ModelProperty prop)
    {
        return prop.DataType?.ToLower() switch
        {
            "string" => prop.IsRequired ? "required string" : "string?",
            "guid" => "Guid",
            "byte[]" => "byte[]",
            "datetime" => "DateTime",
            "boolean" => "bool",
            "integer" => "int",
            _ => "object"
        };
    }

    private string GetDefaultValue(ModelProperty prop)
    {
        return prop.DataType?.ToLower() switch
        {
            "guid" => "Guid.NewGuid()",
            "datetime" => "DateTime.UtcNow",
            "boolean" => "false",
            "integer" => "0",
            _ => "null!"
        };
    }

    private string GetDataTypeAttribute(string dataType)
    {
        return dataType?.ToLower() switch
        {
            "email" => "EmailAddress",
            "phone" => "Phone",
            "url" => "Url",
            _ => null
        };
    }
}
