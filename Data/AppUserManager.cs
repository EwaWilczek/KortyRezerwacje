using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KortyRezerwacje.Data;

// Własny UserManager: każde nowo utworzone konto dostaje automatycznie rolę "User"
public class AppUserManager(
    IUserStore<IdentityUser> store,
    IOptions<IdentityOptions> optionsAccessor,
    IPasswordHasher<IdentityUser> passwordHasher,
    IEnumerable<IUserValidator<IdentityUser>> userValidators,
    IEnumerable<IPasswordValidator<IdentityUser>> passwordValidators,
    ILookupNormalizer keyNormalizer,
    IdentityErrorDescriber errors,
    IServiceProvider services,
    ILogger<UserManager<IdentityUser>> logger)
    : UserManager<IdentityUser>(store, optionsAccessor, passwordHasher, userValidators,
        passwordValidators, keyNormalizer, errors, services, logger)
{
    public override async Task<IdentityResult> CreateAsync(IdentityUser user)
    {
        // Najpierw normalne utworzenie konta
        var result = await base.CreateAsync(user);

        // Jeśli się udało - dopisz rolę User
        if (result.Succeeded)
            await AddToRoleAsync(user, SeedData.UserRole);

        return result;
    }
}
