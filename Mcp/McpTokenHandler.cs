using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Mcp
{
    // MCP ucu için kişisel erişim anahtarı (Bearer token) doğrulaması
    public class McpTokenHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SemaAdi = "McpToken";

        private readonly UserManager<AppUser> _userManager;
        private readonly IUserClaimsPrincipalFactory<AppUser> _claimsFactory;

        public McpTokenHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<AppUser> userManager,
            IUserClaimsPrincipalFactory<AppUser> claimsFactory)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
            _claimsFactory = claimsFactory;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? baslik = Request.Headers.Authorization;
            if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult();

            var token = baslik["Bearer ".Length..].Trim();
            if (string.IsNullOrEmpty(token))
                return AuthenticateResult.Fail("Token boş.");

            var hash = Hashle(token);
            var kullanici = await _userManager.Users.FirstOrDefaultAsync(u => u.McpTokenHash == hash);
            if (kullanici == null)
                return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş token.");

            // Rolleri ve kimlik bilgileriyle birlikte kullanıcıyı oluştur
            var principal = await _claimsFactory.CreateAsync(kullanici);
            var kimlik = new ClaimsIdentity(principal.Claims, SemaAdi);
            var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), SemaAdi);

            return AuthenticateResult.Success(bilet);
        }

        // ---------- Token yardımcıları ----------

        // Örnek: vk_3f9a... (64 karakter rastgele hex)
        public static string YeniTokenUret() =>
            "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        public static string Hashle(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}