using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using CoPetroly.ProjectService.Data;

// Factor 11: Structured logging to stdout
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .Enrich.FromLogContext()
    .CreateLogger();

try
{
    Log.Information("Starting CoPetroly Project Service");
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    // Factor 3 + 4: Config from env, PostgreSQL as backing service
    var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection not set");
    builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connStr));

    // Factor 15: JWT Auth (validates tokens issued by User Service)
    var jwtKey = builder.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException("Jwt__Key not set");
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(o =>
        {
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidateAudience = true,
                ValidateLifetime = true, ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
        });
    builder.Services.AddAuthorization();

    // Factor 13: API First
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "CoPetroly Project Service", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            In = ParameterLocation.Header, Description = "JWT token",
            Name = "Authorization", Type = SecuritySchemeType.Http, Scheme = "bearer"
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        { { new OpenApiSecurityScheme { Reference = new OpenApiReference
            { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() } });
    });

    // Factor 14: Health checks
    builder.Services.AddHealthChecks().AddNpgSql(connStr, name: "postgresql");
    builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
        p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

    var app = builder.Build();

    // Factor 12: Admin process — auto-migrate (with retry for container startup)
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        for (var i = 0; i < 10; i++)
        {
            try { db.Database.Migrate(); Log.Information("Database migrated successfully"); break; }
            catch (Exception ex) when (i < 9)
            {
                Log.Warning("DB not ready, retrying in 3s... ({Attempt}/10): {Msg}", i + 1, ex.Message);
                Thread.Sleep(3000);
            }
        }
    }

    app.UseCors();
    app.UseSerilogRequestLogging();
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/healthz");

    // Factor 9: Graceful shutdown
    var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
    lifetime.ApplicationStopping.Register(() =>
        Log.Information("Project Service shutting down gracefully..."));

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Project Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
