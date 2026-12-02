using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RoyalVilla_API.Models;

namespace RoyalVilla_API.Data;

internal static class LegacyPasswordMigration
{
    public static async Task HashPendingUsersAsync(ApplicationDbContext db, IPasswordHasher<User> hasher)
    {
        // The schema migration prefixes every legacy value with ':', outside the Identity hash's Base64 alphabet.
        // Keep row locks until the hash is committed so concurrent startups cannot hash a row twice.
        while (true)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            var users = await db.Users.FromSqlRaw("""
                SELECT * FROM "Users"
                WHERE "PasswordHash" LIKE ':%'
                ORDER BY "Id" LIMIT 100 FOR UPDATE
                """).ToListAsync();

            if (users.Count == 0)
                return;

            foreach (var user in users)
                user.PasswordHash = hasher.HashPassword(user, user.PasswordHash[1..]);

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            db.ChangeTracker.Clear();
        }
    }
}
