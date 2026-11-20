using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HabitManager.Api.Data;

public class ApiIdentityDbContext(
    DbContextOptions<ApiIdentityDbContext> options ) : IdentityDbContext(options)
{
    
}