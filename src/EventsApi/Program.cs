using System.Reflection;
using System.Text.Json.Serialization;
using EventsApi.Application;
using EventsApi.Application.Services;
using EventsApi.Domain;
using EventsApi.Infrastructure;
using EventsApi.Infrastructure.Persistence;
using EventsApi.Middleware;
using EventsApi.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Единый формат Problem Details: статустные страницы (404/405 на несуществующие маршруты)
// дополняются теми же полями instance и traceId, что и ответы middleware.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
    };
});

// Ошибки валидации и биндинга [ApiController] — та же форма и content-type, что и у middleware.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Title = "Ошибка валидации",
            Status = StatusCodes.Status400BadRequest,
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

        return new ProblemDetailsResult(StatusCodes.Status400BadRequest, problem);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Events API",
        Version = "v1",
        Description = "REST API для управления мероприятиями"
    });

    // XML-комментарии собираются в каждом слое отдельно: Presentation, Application и Domain.
    var xmlAssemblies = new[]
    {
        Assembly.GetExecutingAssembly(),
        typeof(IEventService).Assembly,
        typeof(Event).Assembly
    };

    foreach (var assembly in xmlAssemblies)
    {
        var xmlFile = $"{assembly.GetName().Name}.xml";
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile), includeControllerXmlComments: true);
    }
});

// Composition root: use case'ы и фоновая обработка — в Application,
// доступ к данным (EF Core + PostgreSQL) — в Infrastructure.
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection")!);

var app = builder.Build();

// Схема БД управляется миграциями EF Core: применяются при старте.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Events API v1"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
