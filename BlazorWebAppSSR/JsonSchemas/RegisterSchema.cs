namespace BlazorWebAppSSR.JsonSchemas
{
    public static class JsonSchemas
    {
        public const string RegisterSchema = @"{
        ""$schema"": ""http://json-schema.org/draft-07/schema#"",
        ""title"": ""User Registration"",
        ""type"": ""object"",
        ""required"": [
            ""loginName"",
            ""password"",
            ""confirmPassword"",
            ""email""
        ],
        ""properties"": {
            ""loginName"": {
                ""type"": ""string"",
                ""minLength"": 3,
                ""maxLength"": 100,
                ""pattern"": ""^[a-zA-Z0-9_-]+$"",
                ""description"": ""Unique login name""
            },
            ""email"": {
                ""type"": ""string"",
                ""format"": ""email"",
                ""maxLength"": 255
            },
            ""password"": {
                ""type"": ""string"",
                ""minLength"": 8,
                ""maxLength"": 100,
                ""pattern"": ""^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[@$!%*?&])[A-Za-z\\d@$!%*?&]+$"",
                ""description"": ""Password must contain uppercase, lowercase, number and special character""
            },
            ""confirmPassword"": {
                ""type"": ""string"",
                ""const"": { ""$data"": ""1/password"" }
            },
            ""firstName"": {
                ""type"": ""string"",
                ""maxLength"": 50
            },
            ""lastName"": {
                ""type"": ""string"",
                ""maxLength"": 50
            }
        },
        ""additionalProperties"": false
    }";
    }
}
