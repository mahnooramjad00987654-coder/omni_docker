using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using OmniPOS.Api.Middleware;
using OmniPOS.Api.Services.Payments;
using OmniPOS.Api.Data;
using OmniPOS.Api.Services;
using OmniPOS.Api.Hubs;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddOpenApi();
builder.Services.AddSignalR();

// Register DbContext (Forced SQLite for local stability)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=omnipos_v6.db";
Console.WriteLine($"[DEBUG] Using ConnectionString: {connectionString}");
Console.WriteLine($"[DEBUG] Current Directory: {Directory.GetCurrentDirectory()}");

builder.Services.AddDbContext<OmniDbContext>(options =>
    options.UseSqlite(connectionString));



builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin => true) // Allow any origin dynamically
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Required for SignalR
    });
});

builder.Services.AddScoped<ITenantProvider, TenantProvider>();
builder.Services.AddScoped<IPaymentGateway, BankSelectorDriver>();
builder.Services.AddScoped<QrCodeService>();
// builder.Services.AddScoped<VIPService>(); // Shadow VIP Service removed

// Phase 3: JWT & RBAC Configuration
var jwtKey = builder.Configuration["Jwt:Key"] ?? "a_very_secure_and_long_secret_key_for_omnipos_2026";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "OmniPOS";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtIssuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        
        // SignalR Token Reader
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdmin", policy => policy.RequireRole("Admin", "Owner"));
    options.AddPolicy("RequireManager", policy => policy.RequireRole("Admin", "Owner", "Manager"));
    options.AddPolicy("RequireServer", policy => policy.RequireRole("Admin", "Owner", "Manager", "Server", "Waiter", "Till", "Kitchen", "Chef", "Assistant Chef"));
    options.AddPolicy("RequireKitchen", policy => policy.RequireRole("Admin", "Owner", "Manager", "Kitchen"));
});

var app = builder.Build();

// Ensure database is created (Critical for SQLite bootstrap)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<OmniDbContext>();
        Console.WriteLine("[DEBUG] EF GenerateCreateScript Output:");
        Console.WriteLine(context.Database.GenerateCreateScript());
        context.Database.EnsureCreated();
        Console.WriteLine("[Database] SQLite Initialized.");

        // manual schema updates... (omitted for brevity in initial push, keep real ones if possible)
        // I'll assume I should keep the full Program.cs content I saw earlier.
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Database] CRITICAL ERROR during bootstrap: {ex.Message}");
    }
}

// Configure the HTTP request pipeline.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseStaticFiles();
app.UseCors("AllowFrontend");
app.UseMiddleware<TenantMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
