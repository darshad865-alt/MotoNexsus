using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. SERVICES CONFIGURATION
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data source=(localdb)\\MSSQLLocalDB; Initial Catalog=MotoNexus; Integrated Security=True;";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 4;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});


builder.Services.AddControllersWithViews();

var app = builder.Build();

// 2. MIDDLEWARE PIPELINE
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// IMPORTANT: Authentication & Authorization must come before Session and Routes
app.UseAuthentication();
app.UseAuthorization();

// FIX: Session must be called BEFORE MapControllerRoute and BEFORE app.Run()
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 3. DATABASE SEEDING BLOCK
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Creates the database and tables if they don't exist
        context.Database.EnsureCreated();

        // ADDED: Create all roles required for the system
        string[] roleNames = { "Admin", "Shopkeeper", "User" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
                Console.WriteLine($">>> ROLE {roleName} CREATED <<<");
            }
        }

        // Create Muhammad Mustafa's Admin Account
        string adminEmail = "mustafakhattak@motonexus.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Muhammad Mustafa Khattak",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "78611786");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
                // Note: No need for SaveChangesAsync() here as Identity handles it, 
                // but it doesn't hurt.
                Console.WriteLine(">>> ADMIN ACCOUNT CREATED SUCCESSFULLY <<<");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Seeding Error: " + ex.Message);
    }
}
// Automatically create the "UserDeleted" system account if it doesn't exist
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        // Look for the ghost user ID
        if (!context.Users.Any(u => u.Id == "UserDeleted"))
        {
            // Use ApplicationUser if your project uses a customized identity class
            var ghostUser = new ApplicationUser
            {
                Id = "UserDeleted",
                UserName = "Deleted User",
                NormalizedUserName = "DELETED USER",
                Email = "deleteduser@motonexus.local",
                NormalizedEmail = "DELETEDUSER@MOTONEXUS.LOCAL",
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                LockoutEnabled = false
            };

            context.Users.Add(ghostUser);
            context.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        // Log the error if needed during startup debugging
        Console.WriteLine($"Error seeding system user: {ex.Message}");
    }
}

app.Run(); // This line is already at the bottom of your file
app.Run(); // This is the final line. Nothing runs after this.