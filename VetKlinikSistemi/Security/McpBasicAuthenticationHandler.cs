using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Security
{
    public class McpBasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "McpBasic";
        private readonly UserManager<ApplicationUser> _userManager;

        public McpBasicAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Context.User?.Identity?.IsAuthenticated == true)
            {
                return AuthenticateResult.Success(new AuthenticationTicket(Context.User, Scheme.Name));
            }

            if (!Request.Headers.TryGetValue("Authorization", out var authHeaderValues))
            {
                return AuthenticateResult.NoResult();
            }

            if (!AuthenticationHeaderValue.TryParse(authHeaderValues.ToString(), out var authHeader) ||
                !string.Equals(authHeader.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(authHeader.Parameter))
            {
                return AuthenticateResult.NoResult();
            }

            string decodedCredentials;
            try
            {
                var credentialBytes = Convert.FromBase64String(authHeader.Parameter);
                decodedCredentials = Encoding.UTF8.GetString(credentialBytes);
            }
            catch
            {
                return AuthenticateResult.Fail("Geçersiz Basic Authentication başlığı.");
            }

            int separatorIndex = decodedCredentials.IndexOf(':');
            if (separatorIndex <= 0)
            {
                return AuthenticateResult.Fail("Kullanıcı adı ve şifre formatı hatalı.");
            }

            string email = decodedCredentials[..separatorIndex];
            string password = decodedCredentials[(separatorIndex + 1)..];

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || !await _userManager.CheckPasswordAsync(user, password))
            {
                return AuthenticateResult.Fail("E-posta veya şifre hatalı.");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? user.Email ?? email),
                new Claim(ClaimTypes.Email, user.Email ?? email)
            };

            var roles = await _userManager.GetRolesAsync(user);
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Basic realm=\"ErdemVeterinerlikMCP\"";
            return Task.CompletedTask;
        }
    }
}
