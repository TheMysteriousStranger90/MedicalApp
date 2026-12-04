using System.Security.Claims;
using System.Text;
using Medical.Application.Abstractions.Identity;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Medical.Infrastructure.Identity;

internal sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    private readonly JsonWebTokenHandler handler = new();

    public AccessToken Issue(AuthenticatedUser user, DoctorId? doctorId, PatientId? patientId)
    {
        ArgumentNullException.ThrowIfNull(user);

        var settings = options.Value;
        var now = timeProvider.GetUtcNow();
        var expiresAt = now + settings.AccessTokenLifetime;

        List<Claim> claims =
        [
            new(MedicalClaimTypes.Subject, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(MedicalClaimTypes.Email, user.Email),
            new(MedicalClaimTypes.EmailVerified, user.EmailConfirmed ? "true" : "false", ClaimValueTypes.Boolean),
            .. user.Roles.Select(role => new Claim(MedicalClaimTypes.Role, role))
        ];

        if (doctorId is { } doctor)
        {
            claims.Add(new Claim(MedicalClaimTypes.DoctorId, doctor.ToString()));
        }

        if (patientId is { } patient)
        {
            claims.Add(new Claim(MedicalClaimTypes.PatientId, patient.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha512)
        });

        return new AccessToken(token, expiresAt);
    }
}
