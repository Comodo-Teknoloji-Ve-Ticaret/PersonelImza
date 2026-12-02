using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

public static class PasswordPolicy
{
    public const int MinLength = 10;

    public static void Validate(string? password)
    {
        if (password is null || password.Length < MinLength || password.Length > 128 ||
            !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new BadRequestException($"Şifre en az {MinLength} karakter olmalı, harf ve rakam içermelidir.");
    }
}

public class AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens, ITwoFactorService twoFactor,
    ISecretProtector protector, ICurrentUser me, AccessGuard guard)
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private const string Generic = "E-posta veya şifre hatalı.";
    private static string? _dummyHash;

    public static UserDto ToDto(User u) => new(u.Id, u.UserName, u.FullName, u.Phone, u.Title, u.Role, u.CanCountersign, u.NationalIdProtected is not null,
        u.IsActive, u.TwoFactorEnabled, u.LastLoginAt, u.LockoutEnd, u.MustChangePassword, u.CompanyId, u.Company?.Name, u.CreatedAt);

    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var name = (req.UserName ?? "").Trim().ToLowerInvariant();
        var user = name.Length is > 0 and <= 254 ? await db.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.UserName == name, ct) : null;
        var now = guard.Now;

        if (user is null)
        {
            // Kullanıcı yoksa da aynı sürede yanıt ver: e-posta tahmini zorlaşır.
            hasher.Verify(_dummyHash ??= hasher.Hash(Guid.NewGuid().ToString()), req.Password ?? "");
            guard.Audit("auth.login.failed", "User", null, $"Bilinmeyen kullanıcı: {Text.Clean(name, 64)}");
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException(Generic);
        }
        if (user.LockoutEnd is { } until && until > now)
            throw new UnauthorizedException($"Çok fazla hatalı deneme. Hesap {(int)Math.Ceiling((until - now).TotalMinutes)} dakika kilitli.");

        var companyActive = user.Company is null || user.Company.IsActive;
        if (!hasher.Verify(user.PasswordHash, req.Password ?? "") || !user.IsActive || !companyActive)
        {
            RegisterFailure(user, now, user.IsActive ? companyActive ? "Hatalı şifre" : "Şirket pasif" : "Pasif hesap");
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException(Generic);
        }

        if (user.TwoFactorEnabled)
        {
            await db.SaveChangesAsync(ct);
            return new LoginResponse(true, twoFactor.CreateChallenge(user.Id), null);
        }
        return new LoginResponse(false, null, await SignInAsync(user, now, ct));
    }

    public async Task<AuthResult> LoginTwoFactorAsync(TwoFactorLoginRequest req, CancellationToken ct)
    {
        var userId = twoFactor.ReadChallenge(req.ChallengeToken) ?? throw new UnauthorizedException("Doğrulama süresi doldu. Yeniden giriş yapın.");
        var user = await db.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.Id == userId, ct) ?? throw new UnauthorizedException();
        var now = guard.Now;
        if (user.LockoutEnd is { } until && until > now) throw new UnauthorizedException("Hesap geçici olarak kilitli.");
        var secret = protector.Unprotect(user.TwoFactorSecretProtected);
        if (!user.IsActive || secret is null || !twoFactor.Verify(secret, req.Code))
        {
            RegisterFailure(user, now, "Hatalı doğrulama kodu");
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException("Doğrulama kodu hatalı.");
        }
        return await SignInAsync(user, now, ct);
    }

    private void RegisterFailure(User user, DateTime now, string reason)
    {
        user.FailedLoginCount++;
        if (user.FailedLoginCount >= MaxFailedAttempts)
        {
            user.LockoutEnd = now.Add(LockoutDuration);
            user.FailedLoginCount = 0;
            guard.Audit("auth.lockout", "User", user.Id, user.UserName, user.CompanyId);
        }
        guard.Audit("auth.login.failed", "User", user.Id, reason, user.CompanyId);
    }

    private async Task<AuthResult> SignInAsync(User user, DateTime now, CancellationToken ct)
    {
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = now;
        var (raw, refresh) = NewRefresh(user.Id, Guid.NewGuid(), now);
        db.RefreshTokens.Add(refresh);
        guard.Audit("auth.login", "User", user.Id, Text.Clean(me.UserAgent, 300), user.CompanyId);
        await db.RefreshTokens.Where(t => t.UserId == user.Id && t.ExpiresAt < now.AddDays(-7)).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        return Result(user, raw, refresh);
    }

    public async Task<AuthResult> RefreshAsync(string? raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length > 200) throw new UnauthorizedException();
        var hash = tokens.Hash(raw);
        var token = await db.RefreshTokens.Include(t => t.User).ThenInclude(u => u!.Company).FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
                    ?? throw new UnauthorizedException();
        var now = guard.Now;
        if (token.RevokedAt is not null)
        {
            // Kullanılmış anahtar tekrar geldi: çalınmış olabilir, aynı zincirdeki tüm oturumları kapat.
            await db.RefreshTokens.Where(t => t.FamilyId == token.FamilyId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
            guard.Audit("auth.token.reuse", "User", token.UserId, null, token.User?.CompanyId);
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException();
        }
        if (token.ExpiresAt <= now || token.User is not { IsActive: true } user || user.Company is { IsActive: false })
            throw new UnauthorizedException();

        var (newRaw, next) = NewRefresh(user.Id, token.FamilyId, now);
        token.RevokedAt = now;
        token.ReplacedById = next.Id;
        db.RefreshTokens.Add(next);
        await db.SaveChangesAsync(ct);
        return Result(user, newRaw, next);
    }

    public async Task LogoutAsync(string? raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length > 200) return;
        var hash = tokens.Hash(raw);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null) return;
        token.RevokedAt ??= guard.Now;
        guard.Audit("auth.logout", "User", token.UserId);
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserDto> MeAsync(CancellationToken ct) => ToDto(await CurrentAsync(ct));

    public async Task ChangePasswordAsync(ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await CurrentAsync(ct);
        if (!hasher.Verify(user.PasswordHash, req.CurrentPassword ?? "")) throw new BadRequestException("Mevcut şifre hatalı.");
        PasswordPolicy.Validate(req.NewPassword);
        if (req.NewPassword == req.CurrentPassword) throw new BadRequestException("Yeni şifre eskisiyle aynı olamaz.");
        user.PasswordHash = hasher.Hash(req.NewPassword!);
        user.MustChangePassword = false;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await RevokeAllAsync(db, user.Id, guard.Now, ct);
        guard.Audit("auth.password.changed", "User", user.Id);
        await db.SaveChangesAsync(ct);
    }

    public async Task<TwoFactorSetupDto> BeginTwoFactorAsync(CancellationToken ct)
    {
        var user = await CurrentAsync(ct);
        if (user.TwoFactorEnabled) throw new ConflictException("İki adımlı doğrulama zaten açık.");
        var secret = twoFactor.NewSecret();
        user.TwoFactorSecretProtected = protector.Protect(secret);
        await db.SaveChangesAsync(ct);
        return new TwoFactorSetupDto(secret, twoFactor.OtpAuthUri(secret, user.UserName));
    }

    public async Task EnableTwoFactorAsync(TwoFactorCodeRequest req, CancellationToken ct)
    {
        var user = await CurrentAsync(ct);
        var secret = protector.Unprotect(user.TwoFactorSecretProtected) ?? throw new BadRequestException("Önce kurulumu başlatın.");
        if (!twoFactor.Verify(secret, req.Code)) throw new BadRequestException("Kod hatalı. Uygulamadaki güncel kodu girin.");
        user.TwoFactorEnabled = true;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        guard.Audit("auth.2fa.enabled", "User", user.Id);
        await db.SaveChangesAsync(ct);
    }

    public async Task DisableTwoFactorAsync(TwoFactorCodeRequest req, CancellationToken ct)
    {
        var user = await CurrentAsync(ct);
        if (!hasher.Verify(user.PasswordHash, req.Password ?? "")) throw new BadRequestException("Şifre hatalı.");
        var secret = protector.Unprotect(user.TwoFactorSecretProtected);
        if (user.TwoFactorEnabled && (secret is null || !twoFactor.Verify(secret, req.Code))) throw new BadRequestException("Doğrulama kodu hatalı.");
        user.TwoFactorEnabled = false;
        user.TwoFactorSecretProtected = null;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        guard.Audit("auth.2fa.disabled", "User", user.Id);
        await db.SaveChangesAsync(ct);
    }

    private async Task<User> CurrentAsync(CancellationToken ct) =>
        await db.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.Id == guard.UserId, ct) ?? throw new UnauthorizedException();

    internal static Task RevokeAllAsync(IAppDbContext db, Guid userId, DateTime now, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);

    private (string Raw, RefreshToken Token) NewRefresh(Guid userId, Guid family, DateTime now)
    {
        var raw = tokens.NewToken(48);
        return (raw, new RefreshToken
        {
            UserId = userId,
            FamilyId = family,
            TokenHash = tokens.Hash(raw),
            CreatedAt = now,
            ExpiresAt = now.Add(tokens.RefreshLifetime),
            CreatedIp = me.Ip,
            UserAgent = Text.Clean(me.UserAgent, 300),
        });
    }

    private AuthResult Result(User user, string raw, RefreshToken refresh)
    {
        var (access, exp) = tokens.CreateAccessToken(user);
        return new AuthResult(access, exp, raw, refresh.ExpiresAt, ToDto(user));
    }
}

/// <summary>Kullanıcı yönetimi. Şirket sahibi kendi şirketinin kullanıcılarını, platform yöneticisi herkesi yönetir.</summary>
public class UserService(IAppDbContext db, IPasswordHasher hasher, ISecretProtector protector, AccessGuard guard)
{
    private Guid? Scope(Guid? companyId)
    {
        if (guard.IsPlatformAdmin) return companyId;
        guard.RequireRole(UserRole.Owner);
        return guard.CompanyId;
    }

    public async Task<IReadOnlyList<UserDto>> ListAsync(Guid? companyId, CancellationToken ct)
    {
        var scope = Scope(companyId);
        var q = db.Users.Include(u => u.Company).AsQueryable();
        q = scope is null ? q.Where(u => u.CompanyId == null) : q.Where(u => u.CompanyId == scope);
        return (await q.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync(ct)).Select(AuthService.ToDto).ToList();
    }

    public async Task<UserDto> CreateAsync(Guid? companyId, CreateUserRequest req, CancellationToken ct)
    {
        var scope = Scope(companyId);
        RequireRole(req.Role, scope);
        var name = NormalizeEmail(req.UserName);
        if (await db.Users.AnyAsync(u => u.UserName == name, ct)) throw new ConflictException("Bu e-posta ile kayıtlı bir kullanıcı var.");
        PasswordPolicy.Validate(req.Password);
        var user = new User
        {
            CompanyId = scope,
            UserName = name,
            FullName = Text.Required(req.FullName, 120, "Ad Soyad"),
            Phone = Text.PhoneOptional(req.Phone),
            Title = Text.Clean(req.Title, 80),
            Role = req.Role,
            CanCountersign = req.CanCountersign && scope is not null,
            NationalIdProtected = ProtectNationalId(req.NationalId),
            PasswordHash = hasher.Hash(req.Password!),
            MustChangePassword = true,
            CreatedAt = guard.Now,
        };
        db.Users.Add(user);
        guard.Audit("user.created", "User", user.Id, $"{user.UserName} ({user.Role})", scope);
        await db.SaveChangesAsync(ct);
        return AuthService.ToDto(user);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest req, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        RequireRole(req.Role, user.CompanyId);
        var losingOwner = user.Role is UserRole.Owner or UserRole.PlatformAdmin && (req.Role != user.Role || !req.IsActive);
        if (losingOwner && id == guard.UserId) throw new BadRequestException("Kendi yönetici yetkinizi kaldıramazsınız.");
        if (losingOwner && await db.Users.CountAsync(u => u.CompanyId == user.CompanyId && u.Role == user.Role && u.IsActive, ct) <= 1)
            throw new BadRequestException("En az bir aktif yönetici kalmalıdır.");

        var securityChanged = user.Role != req.Role || user.IsActive != req.IsActive || user.CanCountersign != req.CanCountersign;
        user.FullName = Text.Required(req.FullName, 120, "Ad Soyad");
        user.Phone = Text.PhoneOptional(req.Phone);
        user.Title = Text.Clean(req.Title, 80);
        if (!string.IsNullOrWhiteSpace(req.NationalId)) user.NationalIdProtected = ProtectNationalId(req.NationalId);
        user.Role = req.Role;
        user.CanCountersign = req.CanCountersign && user.CompanyId is not null;
        user.IsActive = req.IsActive;
        if (securityChanged)
        {
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            await AuthService.RevokeAllAsync(db, user.Id, guard.Now, ct);
        }
        guard.Audit("user.updated", "User", user.Id, $"{user.UserName}: rol={user.Role}, aktif={user.IsActive}, imza={user.CanCountersign}", user.CompanyId);
        await db.SaveChangesAsync(ct);
        return AuthService.ToDto(user);
    }

    public async Task ResetPasswordAsync(Guid id, ResetPasswordRequest req, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        PasswordPolicy.Validate(req.NewPassword);
        user.PasswordHash = hasher.Hash(req.NewPassword!);
        user.MustChangePassword = id != guard.UserId;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        await AuthService.RevokeAllAsync(db, user.Id, guard.Now, ct);
        guard.Audit("user.password.reset", "User", user.Id, user.UserName, user.CompanyId);
        await db.SaveChangesAsync(ct);
    }

    public async Task UnlockAsync(Guid id, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        guard.Audit("user.unlocked", "User", user.Id, user.UserName, user.CompanyId);
        await db.SaveChangesAsync(ct);
    }

    private async Task<User> FindAsync(Guid id, CancellationToken ct)
    {
        var user = await db.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException("Kullanıcı bulunamadı.");
        if (!guard.IsPlatformAdmin && (user.CompanyId != guard.CompanyId || guard.Role != UserRole.Owner)) throw new NotFoundException("Kullanıcı bulunamadı.");
        return user;
    }

    private void RequireRole(UserRole role, Guid? scope)
    {
        if (!Enum.IsDefined(role)) throw new BadRequestException("Geçersiz rol.");
        if (role == UserRole.PlatformAdmin && (scope is not null || !guard.IsPlatformAdmin)) throw new BadRequestException("Bu rol yalnız platform hesaplarına verilebilir.");
        if (role != UserRole.PlatformAdmin && scope is null) throw new BadRequestException("Şirket kullanıcısı bir şirkete bağlı olmalıdır.");
    }

    private string? ProtectNationalId(string? raw)
    {
        var v = Text.Clean(raw, 11);
        if (v is null) return null;
        if (!NationalId.IsValid(v)) throw new BadRequestException("T.C. kimlik numarası geçersiz.");
        return protector.Protect(v);
    }

    public static string NormalizeEmail(string? raw)
    {
        var v = Text.Email(raw) ?? throw new BadRequestException("E-posta zorunludur.");
        return v;
    }
}
