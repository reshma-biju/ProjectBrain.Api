using Microsoft.EntityFrameworkCore;
using ProjectBrain.Api.Data;
using ProjectBrain.Api.Services;
using ProjectBrain.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Default")
    )
);
builder.Services.AddScoped<ICurrentUser, FakeCurrentUser>();//Whenever a class requests ICurrentUser, provide a FakeCurrentUser instance.
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
// Item registrations
builder.Services.AddScoped<IItemRepository, ItemRepository>();
builder.Services.AddScoped<IItemService, ItemService>();

// Note registrations
builder.Services.AddScoped<INoteRepository, NoteRepository>();
builder.Services.AddScoped<INoteService, NoteService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Registers the Problem Details service to generate standardized
// error responses for API clients.
builder.Services.AddProblemDetails();

var app = builder.Build();

// Adds exception-handling middleware early in the request pipeline.
// Catches unhandled exceptions from downstream middleware/endpoints
// and returns a safe error response instead of exposing internal details.
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Project Brain API V1");
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
