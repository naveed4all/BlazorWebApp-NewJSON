namespace BlazorAuthJsonApp.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    namespace BlazorJsonSchemaAuth.Models
    {
        public class LoginResponse
        {
            [JsonPropertyName("messageHeader")]
            public MessageHeader MessageHeader { get; set; } = new();

            [JsonPropertyName("data")]
            public LoginData Data { get; set; } = new();
        }

        public class LoginData
        {
            [JsonPropertyName("user")]
            public User User { get; set; } = new();

            [JsonPropertyName("session")]
            public SessionWrapper Session { get; set; } = new();

            [JsonPropertyName("token")]
            public TokenInfo Token { get; set; } = new();
        }

        public class User
        {
            [JsonPropertyName("baseHeaderResponse")]
            public BaseHeaderResponse BaseHeaderResponse { get; set; } = new();

            [JsonPropertyName("contactDetails")]
            public ContactDetails ContactDetails { get; set; } = new();

            [JsonPropertyName("addresses")]
            public List<Address> Addresses { get; set; } = new();
        }

        public class BaseHeaderResponse
        {
            [JsonPropertyName("entityHeader")]
            public EntityHeader EntityHeader { get; set; } = new();

            [JsonPropertyName("auditTrace")]
            public AuditTrace AuditTrace { get; set; } = new();
        }

        public class EntityHeader
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("loginName")]
            public string LoginName { get; set; } = string.Empty;

            [JsonPropertyName("employeeId")]
            public string EmployeeId { get; set; } = string.Empty;

            [JsonPropertyName("parentOrgUnitId")]
            public string ParentOrgUnitId { get; set; } = string.Empty;

            [JsonPropertyName("isGlobalAdmin")]
            public bool IsGlobalAdmin { get; set; }

            [JsonPropertyName("isTotpEnabled")]
            public bool IsTotpEnabled { get; set; }

            [JsonPropertyName("isEmailOTPEnabled")]
            public bool IsEmailOTPEnabled { get; set; }

            [JsonPropertyName("isSMSOTPEnabled")]
            public bool IsSMSOTPEnabled { get; set; }
        }

        public class ContactDetails
        {
            [JsonPropertyName("contactDetailId")]
            public string ContactDetailId { get; set; } = string.Empty;

            [JsonPropertyName("contactPersonName")]
            public PersonName ContactPersonName { get; set; } = new();

            [JsonPropertyName("emails")]
            public List<Email> Emails { get; set; } = new();

            [JsonPropertyName("phones")]
            public List<Phone> Phones { get; set; } = new();
        }

        public class PersonName
        {
            [JsonPropertyName("nameId")]
            public string NameId { get; set; } = string.Empty;

            [JsonPropertyName("firstName")]
            public string FirstName { get; set; } = string.Empty;

            [JsonPropertyName("lastName")]
            public string LastName { get; set; } = string.Empty;

            [JsonPropertyName("displayName")]
            public string DisplayName { get; set; } = string.Empty;
        }

        public class Email
        {
            [JsonPropertyName("emailId")]
            public string EmailId { get; set; } = string.Empty;

            [JsonPropertyName("email")]
            public string EmailAddress { get; set; } = string.Empty;

            [JsonPropertyName("isPrimary")]
            public bool IsPrimary { get; set; }
        }

        public class Phone
        {
            [JsonPropertyName("phoneId")]
            public string PhoneId { get; set; } = string.Empty;

            [JsonPropertyName("phoneNumber")]
            public string PhoneNumber { get; set; } = string.Empty;

            [JsonPropertyName("isPrimary")]
            public bool IsPrimary { get; set; }
        }

        public class Address
        {
            [JsonPropertyName("addressId")]
            public string AddressId { get; set; } = string.Empty;

            [JsonPropertyName("line1")]
            public string Line1 { get; set; } = string.Empty;

            [JsonPropertyName("city")]
            public string City { get; set; } = string.Empty;

            [JsonPropertyName("state")]
            public string State { get; set; } = string.Empty;

            [JsonPropertyName("postalCode")]
            public string PostalCode { get; set; } = string.Empty;

            [JsonPropertyName("country")]
            public string Country { get; set; } = string.Empty;
        }

        public class SessionWrapper
        {
            [JsonPropertyName("session")]
            public Session Session { get; set; } = new();

            [JsonPropertyName("auditTrace")]
            public AuditTrace AuditTrace { get; set; } = new();
        }

        public class Session
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("userId")]
            public string UserId { get; set; } = string.Empty;

            [JsonPropertyName("terminalId")]
            public string TerminalId { get; set; } = string.Empty;

            [JsonPropertyName("status")]
            public string Status { get; set; } = string.Empty;

            [JsonPropertyName("createdAt")]
            public DateTime CreatedAt { get; set; }

            [JsonPropertyName("lastActivity")]
            public DateTime? LastActivity { get; set; }

            [JsonPropertyName("user")]
            public EntityHeader User { get; set; }
        }

        public class TokenInfo
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("sessionId")]
            public string SessionId { get; set; } = string.Empty;

            [JsonPropertyName("token")]
            public string Token { get; set; } = string.Empty;

            [JsonPropertyName("status")]
            public string Status { get; set; } = string.Empty;

            [JsonPropertyName("expiresAt")]
            public DateTime? ExpiresAt { get; set; }

            [JsonPropertyName("issuedAt")]
            public DateTime? IssuedAt { get; set; }

            [JsonPropertyName("tokenType")]
            public string TokenType { get; set; } = "Bearer";
        }

        public class AuditTrace
        {
            [JsonPropertyName("createdBy")]
            public string CreatedBy { get; set; } = string.Empty;

            [JsonPropertyName("createdDate")]
            public DateTime CreatedDate { get; set; }

            [JsonPropertyName("lastModifiedBy")]
            public string? LastModifiedBy { get; set; }

            [JsonPropertyName("lastModifiedDate")]
            public DateTime LastModifiedDate { get; set; }
        }
    }
}
