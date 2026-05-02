using licos_be.BackgroundJobs;
using licos_be.Configuration;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Repositories;
using licos_be.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Net;
using System.Text;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});

// QuestPDF License
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://localhost:7223", "http://localhost:5200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials(); 
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "licos-be", Version = "v1" });
    c.CustomSchemaIds(t => t.FullName); 

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});


builder.Services.AddDbContext<LicosDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
//SignR
builder.Services.AddSignalR();

// JWT
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSection["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // 1. Lấy token từ cookie
                if (context.Request.Cookies.ContainsKey("access_token"))
                {
                    context.Token = context.Request.Cookies["access_token"];
                }

                // 2. Lấy token từ query (SignalR)
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    (path.StartsWithSegments("/notificationHub") ||
                     path.StartsWithSegments("/chatHub")))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

//// DI services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IGoogleTokenVerifier, GoogleTokenVerifier>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISubmissionService, SubmissionService>();
builder.Services.AddScoped<IAppealCaseService, licos_be.Services.AppealCaseService>();
builder.Services.AddScoped<IAdminCompetitionStatusDemoService, AdminCompetitionStatusDemoService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services.AddScoped<ITeamRepository, TeamRepository>();
builder.Services.AddScoped<ICompetitionRepository, CompetitionRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<ICompetitionService, CompetitionService>();
builder.Services.AddScoped<ICompetitionCommentService, CompetitionCommentService>();
builder.Services.AddScoped<ICompetitionStatusUpdateService, CompetitionStatusUpdateService>();
builder.Services.AddScoped<IParticipantRepository, ParticipantRepository>();
builder.Services.AddScoped<IPrizeRepository, PrizeRepository>();
builder.Services.AddScoped<IParticipantService, ParticipantService>();
builder.Services.AddScoped<IPrizeService, PrizeService>();

// Score & Submission
builder.Services.AddScoped<ISubmissionRepository, SubmissionRepository>();
builder.Services.AddScoped<IScoreRepository, ScoreRepository>();
builder.Services.AddScoped<IScoreService, ScoreService>();

//Finalize
builder.Services.AddScoped<IFinalizeRepository, FinalizeRepository>();
builder.Services.AddScoped<IFinalizeCompetitionService, FinalizeCompetitionService>();
builder.Services.AddScoped<IOfficialScoreRepository, OfficialScoreRepository>();
builder.Services.AddScoped<ISubmissionLikeRepository, SubmissionLikeRepository>();

// Notification
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<INotificationTemplateService, NotificationTemplateService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
// Notification Background Jobs
builder.Services.AddHostedService<SubmissionReminderJob>();
builder.Services.AddHostedService<CompetitionReminderJob>();
builder.Services.AddHostedService<AppealReminderJob>();
builder.Services.AddHostedService<JudgeGradingReminderJob>();

// Score Finalize
builder.Services.AddScoped<IScoreFinalizationRepository, ScoreFinalizationRepository>();
builder.Services.AddScoped<IScoreFinalizationService, ScoreFinalizationService>();

// Publish Result
builder.Services.AddScoped<IPublishResultService, PublishResultService>();

// Chat
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IChatRepository, ChatRepository>();

// Media
builder.Services.Configure<CloudinarySettings>(builder.Configuration.GetSection("Cloudinary"));
builder.Services.Configure<CompetitionStatusUpdateOptions>(builder.Configuration.GetSection("CompetitionStatusUpdate"));
builder.Services.AddScoped<IMediaService, MediaService>();
builder.Services.AddScoped<ICertificateRepository, CertificateRepository>();
builder.Services.AddScoped<ICertificateService, CertificateService>();
builder.Services.AddHostedService<CompetitionStatusUpdateWorker>();

builder.Services.AddScoped<IPublicPostService, PublicPostService>();
builder.Services.AddScoped<IProfileService, ProfileService>();


var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        //var db = scope.ServiceProvider.GetRequiredService<LicosDbContext>();
         //db.Database.EnsureDeleted();   // DA XOA: dong nay xoa toan bo DB moi lan chay!
        //var created = db.Database.EnsureCreated();  // Chi tao DB neu chua ton tai


            //Console.WriteLine("--> Commencing Database Seeding...");
            //var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            //licos_be.Data.DatabaseSeeder.SeedAsync(db, config).Wait();
            //Console.WriteLine("--> Database Seeding Completed Successfully.");
    }

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "licos-be v1");
        c.EnablePersistAuthorization(); 
    });
}

app.UseMiddleware<licos_be.Middleware.GlobalExceptionMiddleware>();
app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<licos_be.Middleware.LastSeenMiddleware>();

// SignalR 
app.MapHub<NotificationHub>("/notificationHub");
app.MapHub<ChatHub>("/chatHub");

app.MapControllers();
app.Run();
