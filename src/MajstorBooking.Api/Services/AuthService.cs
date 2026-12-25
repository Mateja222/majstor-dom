using System.Security.Claims;
using System.Text;
using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MajstorBooking.Api.Services;

public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string Key { get; set; } = "";
    public int ExpiresHours { get; set; } = 8;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));
}

public class AuthService(AppDbContext db, IPasswordHasher<User> hasher, JwtOptions jwt, LocalClock clock)
{
    public async Task<AuthResultDto> RegisterClientAsync(RegisterClientDto dto)
    {
        var user = await CreateUserAsync(dto.Email, dto.Password, dto.FullName, dto.Phone, UserRole.Client);
        await SaveNewUserAsync();
        return CreateResult(user);
    }

    public async Task<AuthResultDto> RegisterCraftsmanAsync(RegisterCraftsmanDto dto)
    {
        if (!await db.Professions.AnyAsync(p => p.Id == dto.ProfessionId))
            throw AppException.BadRequest("Izabrana profesija ne postoji.");

        var user = await CreateUserAsync(dto.Email, dto.Password, dto.FullName, dto.Phone, UserRole.Craftsman);
        user.Craftsman = new CraftsmanProfile
        {
            ProfessionId = dto.ProfessionId,
            City = dto.City.Trim(),
            CitySearch = Helpers.ToSearchText(dto.City),
            Bio = dto.Bio,
            YearsOfExperience = dto.YearsOfExperience,
            // Početno radno vreme pon-pet 08-16; majstor ga menja u svom kalendaru.
            WorkingHours = Enumerable.Range(1, 5)
                .Select(d => new WorkingHours { Day = (DayOfWeek)d, Start = new(8, 0), End = new(16, 0) })
                .ToList()
        };
        await SaveNewUserAsync();
        return CreateResult(user);
    }

    public async Task<AuthResultDto> LoginAsync(LoginDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var user = await db.Users.Include(u => u.Craftsman).SingleOrDefaultAsync(u => u.Email == email);

        // Ista poruka u oba slučaja, da se ne otkriva da li nalog postoji.
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
            throw AppException.Unauthorized("Pogrešan email ili lozinka.");
        // Tek posle ispravne lozinke, da drugi ne saznaju da je nalog blokiran.
        if (user.BlockedAtUtc is not null)
            throw new AppException(StatusCodes.Status403Forbidden, $"Nalog je blokiran. Razlog: {user.BlockReason}");

        return CreateResult(user);
    }

    public async Task<UserDto> GetMeAsync(int userId)
    {
        var user = await db.Users.Include(u => u.Craftsman).SingleOrDefaultAsync(u => u.Id == userId)
            ?? throw AppException.Unauthorized("Nalog više ne postoji.");
        return ToDto(user);
    }

    /// <summary>
    /// Pravi administratora iz podešavanja (Admin:Email i Admin:Password), jer se taj nalog ne može registrovati na sajtu.
    /// Postojeći nalog se ne menja.
    /// </summary>
    public async Task EnsureAdminAsync(string email, string password)
    {
        if (password.Length < 8)
            throw new InvalidOperationException("Admin:Password mora imati najmanje 8 karaktera.");
        email = NormalizeEmail(email);
        var existing = await db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (existing is { Role: not UserRole.Admin })
            throw new InvalidOperationException($"Admin:Email ({email}) već koristi klijent ili majstor. Izaberite drugu adresu.");
        if (existing is not null) return;
        await CreateUserAsync(email, password, "Administrator", "", UserRole.Admin);
        await SaveNewUserAsync();
    }

    private async Task<User> CreateUserAsync(string email, string password, string fullName, string phone, UserRole role)
    {
        email = NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.Email == email))
            throw EmailTaken();

        var user = new User
        {
            Email = email, FullName = fullName.Trim(), Phone = phone.Trim(), Role = role, CreatedAtUtc = clock.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        return user;
    }

    private async Task SaveNewUserAsync()
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dve registracije sa istim emailom u istom trenutku: drugu zaustavlja jedinstveni indeks.
            throw EmailTaken();
        }
    }

    private static AppException EmailTaken() => AppException.Conflict("Nalog sa ovom email adresom već postoji.");

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private AuthResultDto CreateResult(User user)
    {
        var expires = clock.UtcNow.AddHours(jwt.ExpiresHours);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            ]),
            SigningCredentials = new SigningCredentials(jwt.SigningKey, SecurityAlgorithms.HmacSha256)
        });
        return new AuthResultDto(token, expires, ToDto(user));
    }

    private static UserDto ToDto(User u) => new(u.Id, u.Email, u.FullName, u.Phone, u.Role, u.Craftsman?.Id);
}
