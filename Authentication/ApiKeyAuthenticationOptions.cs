using Microsoft.AspNetCore.Authentication;

namespace StudentInformationSys.Authentication
{
    public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
    {
        public const string DefaultScheme = "ApiKeyScheme";
        public string HeaderName { get; set; } = "X-API-KEY";
    }
}
