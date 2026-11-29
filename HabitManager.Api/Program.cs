using HabitManager.Api.Data;
using HabitManager.Api.ErrorHandling;
using HabitManager.Application.Interfaces;
using HabitManager.Application.Services;
using HabitManager.Infrastructure.Identity;
using HabitManager.Infrastructure.Persistence;
using HabitManager.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var connectionString =
    builder.Configuration.GetConnectionString("HabitDatabase")
    ?? throw new InvalidOperationException(
        "Connection string 'HabitDatabase' was not found.");

builder.Services.AddDbContext<HabitDbContext>(options =>
    options.UseSqlServer(connectionString));

var identityConnectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApiIdentityDbContext>(options =>
    options.UseSqlServer(identityConnectionString));

builder.Services.AddAuthorization();

builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApiIdentityDbContext>();

builder.Services.AddScoped<IHabitRepository, HabitRepository>();
builder.Services.AddScoped<HabitApplicationService>();

builder.Services.AddControllers();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/auth").MapIdentityApi<ApplicationUser>();

app.MapControllers();

app.Run();