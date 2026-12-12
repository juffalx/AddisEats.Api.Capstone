
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.Middleware;
using AddisEats.Api.Services;
using AddisEats.Api.Services.MenuItemService;
using AddisEats.Api.Services.OrderService;
using AddisEats.Api.Services.RestaurantService;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using AddisEats.Api.Authorization;
using AddisEats.Api.Services.FileStorage;
using AddisEats.Api.Notifications;
using AddisEats.Api.Hubs;
using AddisEats.Data;
using AddisEats.Api.Services.ComplaintService;
using AddisEats.Api.Ai;
using AddisEats.Api.Jobs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

    options.IncludeXmlComments(xmlPath);

    // Swagger JWT Bearer configuration
    options.AddSecurityDefinition("Bearer",
        new Microsoft.OpenApi.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.ParameterLocation.Header,
            Description = "Enter your JWT access token"
        });

    options.AddSecurityRequirement(document =>
        new Microsoft.OpenApi.OpenApiSecurityRequirement
        {
            [new Microsoft.OpenApi.OpenApiSecuritySchemeReference(
                "Bearer", document)] = []
        });
});

var jwtOptions = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtOptions>()!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SecretKey)
            )
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IMenuItemService, MenuItemService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<AsyncActionFilter>();
builder.Services.AddScoped<PasswordService>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IAuthorizationHandler, OrderOwnerHandler>();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<IEmailSender, FileEmailSender>();
builder.Services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
builder.Services.AddSingleton<IEventBus, InProcessEventBus>();
builder.Services.AddScoped<IEventHandler<OrderPlaced>, OrderPlacedEmailHandler>();
builder.Services.AddSignalR();
builder.Services.AddScoped<IEventHandler<OrderStatusChanged>, OrderStatusChangedHubHandler>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IComplaintService, ComplaintService>();
builder.Services.AddSingleton<IJobQueue, JobQueue>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(30));
builder.Services.Configure<AiOptions>(builder.Configuration.GetSection("Ai"));
builder.Services.AddHostedService<OrphanedFileSweeper>();
builder.Services.AddHttpClient<HostedAiClient>((sp, c) =>
{
    var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiOptions>>().Value;
    c.BaseAddress = new Uri(string.IsNullOrWhiteSpace(o.BaseUrl) ? "http://localhost/" : o.BaseUrl);
    c.Timeout = TimeSpan.FromSeconds(o.TimeoutSeconds);
    if (!string.IsNullOrWhiteSpace(o.ApiKey))
        c.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", o.ApiKey);
});
builder.Services.AddScoped<FakeAiClient>();
builder.Services.AddScoped<IAiClient, SwitchableAiClient>();   // the flag lives here
builder.Services.AddScoped<IEventHandler<ComplaintRaised>, ComplaintRaisedHandler>(); builder.Services.AddControllers(options =>
{
    options.Filters.Add<AsyncActionFilter>();
})
.AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.DefaultIgnoreCondition =
        JsonIgnoreCondition.WhenWritingNull;
});

builder.Logging.AddConsole(options =>
{
    options.IncludeScopes = true;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 2 * 1024 * 1024;
});



var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var passwords = scope.ServiceProvider.GetRequiredService<PasswordService>();

    var owner = new User
    {
        PhoneNumber = "0910203040",
        Role = UserRole.Restaurant
    };
    owner.PasswordHash = passwords.HashPassword(owner, "Restaurant#123");

    Seed.allUsers.Add(owner);
}

// Custom middleware
app.UseMiddleware<CorreletionIdMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();

app.Map("/admin", admin =>
{
    admin.UseMiddleware<ApiKeyMiddleware>();

    admin.Run(async context =>
    {
        await context.Response.WriteAsync("እንኳን ወደ አድሚን ፔጅ መጣችሁ foor testing purpose");
    });
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (app.Environment.IsDevelopment())
{
    app.MapPost("/dev/ai/parse", (ParseProbe p) =>
        Results.Ok(AiResponseParser.Parse(p.Raw))).AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseCors("frontend");

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseMiddleware<SecurityHeadersMiddleware>();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapHub<OrderHub>("/hubs/orders");

app.MapPost("/dev/jobs/trap", (IJobQueue queue, ILogger<Program> log, CancellationToken requestToken) =>
{
    // WRONG: captures the REQUEST token inside the job.
    queue.TryEnqueue(new Job("trap-wrong", async (sp, stopping) =>
    {
        await Task.Delay(500, CancellationToken.None);
        log.LogWarning("WRONG: request token cancelled? {Cancelled}", requestToken.IsCancellationRequested);
        requestToken.ThrowIfCancellationRequested();
        log.LogInformation("WRONG job finished");
    }));

    // RIGHT: uses the token the worker passes in.
    queue.TryEnqueue(new Job("trap-right", async (sp, stopping) =>
    {
        await Task.Delay(500, stopping);
        log.LogInformation("RIGHT: worker token cancelled? {Cancelled}", stopping.IsCancellationRequested);
    }));

    return Results.Accepted();
}).AllowAnonymous();
app.Run();
