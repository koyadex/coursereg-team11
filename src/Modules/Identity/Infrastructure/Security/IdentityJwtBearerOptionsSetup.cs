using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace CourseReg.Modules.Identity.Infrastructure.Security;

// Cấu hình TokenValidationParameters chuẩn của Identity cho JwtBearerOptions mà không ghi đè Events của lớp Web.
internal sealed class IdentityJwtBearerOptionsSetup : IConfigureNamedOptions<JwtBearerOptions>
{
    private readonly JwtTokenService _jwtTokenService;

    public IdentityJwtBearerOptionsSetup(JwtTokenService jwtTokenService)
    {
        _jwtTokenService = jwtTokenService;
    }

    public void Configure(string? name, JwtBearerOptions options)
    {
        if (string.Equals(name, JwtBearerDefaults.AuthenticationScheme, StringComparison.Ordinal))
        {
            Configure(options);
        }
    }

    public void Configure(JwtBearerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.MapInboundClaims = false;
        _jwtTokenService.ConfigureValidationParameters(options.TokenValidationParameters);
    }
}
