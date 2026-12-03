using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TripSplit.Data;
using TripSplit.Models.Interfaces;
using TripSplit.Models.Repositories;
using TripSplit.Services;
using TripSplit.Hubs;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

// Dapper + repositories
builder.Services.AddScoped<DbConnectionFactory>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));   // generic repository
builder.Services.AddScoped<IGroupRepository, GroupRepository>();
builder.Services.AddScoped<IGroupMemberRepository, GroupMemberRepository>();
builder.Services.AddScoped<IExpenseRepository, ExpenseRepository>();

// In-memory cache
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IUserDirectory, UserDirectory>();
builder.Services.AddScoped<IGroupInfoCache, GroupInfoCache>();

// Sessions
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession();            // after UseRouting, before the endpoints
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();
app.MapHub<NotificationHub>("/notificationHub");

app.Run();