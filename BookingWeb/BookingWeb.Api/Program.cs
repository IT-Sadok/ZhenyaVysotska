using BookingWeb.Api.Authentication;
using BookingWeb.Api.Extensions;
using BookingWeb.Api.Handlers;
using BookingWeb.Api.OpenApi;
using BookingWeb.Api.RateLimiting;
using BookingWeb.Api.Validation;
using BookingWeb.Application;
using BookingWeb.Application.Common.Interfaces;
using BookingWeb.Infrastructure;
using BookingWeb.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserContext, HttpUserContext>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddApiRateLimiting(builder.Configuration);

builder.Services.AddEndpointGroups(typeof(BookingWeb.Api.Program).Assembly);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecurityOperationTransformer>();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.UseExceptionHandler(); 

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .AddPreferredSecuritySchemes("Bearer"));
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGroup("/api")
    .WithValidation()
    .MapEndpointGroups();

app.Run();

namespace BookingWeb.Api
{
    public partial class Program { }
}