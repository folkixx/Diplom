using System.Text;
using Diplom.API.Filters;
using Diplom.API.Hubs;
using Diplom.API.Middleware;
using Diplom.API.Services;
using Diplom.Entities;
using Diplom.Repositories;
using Diplom.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // За reverse proxy (nginx): доверяем заголовкам от прокси. На VPS доступ только с localhost к Kestrel.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// DbContext + PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Host=localhost;Port=5432;Database=diplom;Username=postgres;Password=postgres";
    options.UseNpgsql(connectionString);
});

builder.Services.AddHttpContextAccessor();

// Repositories & Services
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICurrentUserService, Diplom.API.Services.CurrentUserService>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IBoardRepository, BoardRepository>();
builder.Services.AddScoped<IBoardColumnRepository, BoardColumnRepository>();
builder.Services.AddScoped<IBoardService, BoardService>();
builder.Services.AddScoped<IProjectTaskRepository, ProjectTaskRepository>();
builder.Services.AddScoped<IProjectTaskService, ProjectTaskService>();
builder.Services.AddScoped<ITaskCommentRepository, TaskCommentRepository>();
builder.Services.AddScoped<ITaskActivityLogRepository, TaskActivityLogRepository>();
builder.Services.AddScoped<IProjectRealtimeNotifier, ProjectRealtimeNotifier>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationCreationService, NotificationCreationService>();
builder.Services.AddScoped<ITaskAttachmentRepository, TaskAttachmentRepository>();
builder.Services.AddScoped<IAttachmentFileStorage, Diplom.API.Services.DiskAttachmentFileStorage>();
builder.Services.AddScoped<ITaskAttachmentService, TaskAttachmentService>();
builder.Services.AddScoped<IProjectChatMessageRepository, ProjectChatMessageRepository>();
builder.Services.AddScoped<IProjectChatService, ProjectChatService>();

builder.Services.AddSignalR().AddJsonProtocol(opts =>
{
    opts.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

// JWT: секрет берётся из конфига (appsettings) или из переменной окружения Jwt__Secret (два подчёркивания).
// Для продакшена задай в хосте переменную Jwt__Secret — так ключ не попадёт в репозиторий.
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret не задан. Укажи в appsettings.json или переменную окружения Jwt__Secret.");
if (jwtSecret.Length < 32)
    throw new InvalidOperationException("Jwt:Secret должен быть не короче 32 символов.");
var key = Encoding.UTF8.GetBytes(jwtSecret);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        // SignalR: WebSocket не отправляет заголовки при первом запросе — токен передаём в query string
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var path = context.Request.Path;
                if (path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase))
                {
                    var token = context.Request.Query["access_token"].FirstOrDefault();
                    if (!string.IsNullOrEmpty(token))
                        context.Token = token;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiResultFilter>();
})
.AddJsonOptions(opts =>
{
    opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Diplom API",
        Version = "v1",
        Description = "API проектов, канбан-досок, задач и уведомлений.\n\n" +
            "**Формат ответа:** все ответы обёрнуты в ApiResult: при успехе — `{ \"success\": true, \"data\": ... }`, при ошибке — `{ \"success\": false, \"error\": { \"code\": \"...\", \"message\": \"...\", \"details\": null } }`. Коды ошибок: BAD_REQUEST, UNAUTHORIZED, FORBIDDEN, NOT_FOUND, INTERNAL_ERROR."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT: укажи access_token (Bearer <token>)",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
    var xmlPath = Path.Combine(AppContext.BaseDirectory, "Diplom.API.xml");
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
    c.EnableAnnotations();
    c.OperationFilter<Diplom.API.Swagger.SwaggerExampleOperationFilter>();
});

var app = builder.Build();

// Seed default users on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (!await db.Users.AnyAsync())
    {
        var seedUsers = new[]
        {
            new User
            {
                Username = "Boss",
                Email = "boss@system.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Boss", BCrypt.Net.BCrypt.GenerateSalt(12)),
                Role = RoleConstants.Boss,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                Username = "HeadDep",
                Email = "headdep@system.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("HeadDep", BCrypt.Net.BCrypt.GenerateSalt(12)),
                Role = RoleConstants.HeadDep,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                Username = "Worker",
                Email = "worker@system.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Work", BCrypt.Net.BCrypt.GenerateSalt(12)),
                Role = RoleConstants.Worker,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                Username = "Admin",
                Email = "admin@system.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin", BCrypt.Net.BCrypt.GenerateSalt(12)),
                Role = RoleConstants.Admin,
                CreatedAt = DateTime.UtcNow
            }
        };

        db.Users.AddRange(seedUsers);
        await db.SaveChangesAsync();
    }
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseForwardedHeaders();
app.UseHttpsRedirection();

var spaIndexPath = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html");
var serveSpa = File.Exists(spaIndexPath);
if (serveSpa)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseRoleChecking();
app.UseAuthorization();

app.MapGet("/health", () => Results.Text("ok", "text/plain"));

app.MapControllers();
app.MapHub<ProjectHub>("/hubs/project");

if (serveSpa)
    app.MapFallbackToFile("index.html");

app.Run();
