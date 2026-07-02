using Serilog;
using TicketBox.Api.Middleware;
using TicketBox.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Structured logging: read sinks/levels from configuration and enrich with request context.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddControllers();

// OpenAPI/Swagger so the API surface is browsable during development.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "TicketBox API", Version = "v1" });
});

// Infrastructure layer (EF Core, persistence). Keeps Program.cs free of concrete dependencies.
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Global exception handling must run first so it wraps the entire pipeline.
app.UseMiddleware<GlobalExceptionMiddleware>();

// Log one structured summary line per HTTP request (method, path, status, elapsed).
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "TicketBox API v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposed so integration tests can reference the API host via WebApplicationFactory<Program>.
public partial class Program { }
