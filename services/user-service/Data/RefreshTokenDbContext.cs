using Microsoft.EntityFrameworkCore;
using UserService.Models;

namespace UserService.Data;

public partial class UserDbContext
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
}
