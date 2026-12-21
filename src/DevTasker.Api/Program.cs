using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;

using DevTasker.Api;
using DevTasker.Application;
using DevTasker.Domain;
using DevTasker.Infrastructure;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Provide the JWT token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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
builder.Services.AddControllers();
builder.Services.AddExceptionHandler<ExceptionHandling>();
builder.Services.AddProblemDetails();
builder.Services.AddScoped<INotificationSender, EmailNotificationSender>();
builder.Services.AddScoped<IUserRepository, EfUserRepository>();
builder.Services.AddScoped<ITaskRepository, EfTaskRepository>();
builder.Services.AddScoped<TaskAssignedNotificationService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var settings = builder.Configuration
            .GetSection("JwtSettings").Get<JwtSettings>()!;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = settings.Issuer,
            ValidAudience = settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(settings.Secret))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<DevTaskerDbContext>(options =>
    //options.UseSqlServer(connectionString)
    options.UseNpgsql(connectionString)
    );
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseCors("AngularClient");
app.MapControllers();

app.MapHealthChecks("/health");

app.MapPost("api/tasks/assign", async (AssignTaskRequest request, TaskAssignedNotificationService service) =>
{
    await service.NotifyTaskAssignedAsync(request.UserId, request.TaskTitle);

    return Results.Ok();
});

app.MapGet("api/tasks", async (ITaskService service) =>
{
    var tasks = await service.GetAllTaskItemsAsync();

    var response = tasks.Select(t => new TaskResponse(
        t.Id,
        t.Title,
        t.Description,
        t.Status,
        t.AssignedUser?.Name ?? "Unassigned",
        t.AssignedUser?.Id));

    return Results.Ok(response);
});

app.MapGet("api/tasks/{id}", async (Guid id, ITaskService service) =>
{
    var task = await service.GetTaskItemAsync(id);
    if (task is null)
        throw new TaskNotFoundException(id);

    var response = new TaskResponse(
    task.Id,
    task.Title,
    task.Description,
    task.Status,
    task.AssignedUser?.Name ?? "Unassigned",
    task.AssignedUser?.Id);

    return Results.Ok(response);
});

app.MapPost("api/tasks", async (CreateTaskRequest request, ITaskService service, IUserRepository userRepo, HttpContext httpContext) =>
{
    User? user = null;
    if (request.UserId.HasValue)
    {
        user = await userRepo.GetByIdAsync(request.UserId.Value);
        if (user is null)
            throw new UserNotFoundException(request.UserId.Value);
    }

    var userIdStr = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var ownerId = Guid.Parse(userIdStr!);

    var taskItem = new TaskItem(request.Title, ownerId, request.Description, request.Status, user);
    await service.AddNewTaskItemAsync(taskItem);

    return Results.Created($"/api/tasks/{taskItem.Id}", taskItem.Id);
});

app.MapDelete("api/tasks/{id}", async (Guid id, ITaskService service) =>
{
    var taskItem = await service.RemoveTaskItemAsync(id);
    if (taskItem is null)
        throw new TaskNotFoundException(id);
    return Results.NoContent();
});

app.MapPut("api/tasks/{id}", async (Guid id, UpdateTaskRequest request, ITaskService service) =>
{
    var appRequest = new UpdateTaskItemRequest(request.Title, request.Description, request.Status, request.UserId);
    var taskItem = await service.UpdateTaskItemAsync(id, appRequest);
    if (taskItem is null)
    {
        throw new TaskNotFoundException(id);
    }

    var response = new TaskResponse(
    taskItem.Id,
    taskItem.Title,
    taskItem.Description,
    taskItem.Status,
    taskItem.AssignedUser?.Name ?? "Unassigned",
    taskItem.AssignedUser?.Id);

    return Results.Ok(response);
});

app.Run();

public record AssignTaskRequest(Guid UserId, string TaskTitle);
public record TaskResponse(Guid Id, string Title, string? Description, bool Status, string UserName, Guid? UserId);
public record CreateTaskRequest([Required] [MaxLength(256)] string Title, string? Description, bool? Status, Guid? UserId);
public record UpdateTaskRequest([Required][MaxLength(256)] string Title, string? Description, bool? Status, Guid? UserId);

public partial class Program { }
