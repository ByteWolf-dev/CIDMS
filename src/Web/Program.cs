using System.Text.Json.Serialization;
using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Interfaces;
using Dms.Core.Queries;
using Dms.Core.Services;
using Dms.Web.Configuration;
using Dms.Web.DTOs;
using Dms.Web.Mapping;
using Dms.Web.Middleware;
using Dms.Web.Validators;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Controllers. Every POST, PUT and DELETE needs a valid antiforgery token.
builder.Services
    .AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        // FluentValidation checks required fields, so MVC does not have to.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddDmsSwagger();

// Database and login
builder.Services.AddDbContext<DmsDbContext>((services, options) =>
    options.UseSqlServer(services.GetRequiredService<IConfiguration>().GetConnectionString("Dms")));
builder.Services.AddDmsAuthentication();

// Validation and mapping
builder.Services.AddTransient<IValidator<LoginRequest>, LoginRequestValidator>();
builder.Services.AddTransient<IValidator<PageQuery>, PageQueryValidator>();
builder.Services.AddTransient<IValidator<DocumentQuery>, DocumentQueryValidator>();
builder.Services.AddTransient<IValidator<UploadDocumentRequest>, UploadDocumentRequestValidator>();
builder.Services.AddTransient<IValidator<UploadVersionRequest>, UploadVersionRequestValidator>();
builder.Services.AddTransient<IValidator<UpdateDocumentRequest>, UpdateDocumentRequestValidator>();
builder.Services.AddTransient<IValidator<RowVersionRequest>, RowVersionRequestValidator>();
builder.Services.AddTransient<IValidator<RejectVersionRequest>, RejectVersionRequestValidator>();
builder.Services.AddTransient<IValidator<CreateCategoryDto>, CreateCategoryDtoValidator>();
builder.Services.AddTransient<IValidator<UpdateCategoryDto>, UpdateCategoryDtoValidator>();
builder.Services.AddSingleton(MappingConfiguration.Create());

// Business services
builder.Services.AddScoped<ICrudService<CategoryDto, CreateCategoryDto, UpdateCategoryDto>, CategoryService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<WorkflowService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<DemoDataSeeder>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // gives empty 401/403/404 responses a ProblemDetails body
app.UseHttpsRedirection();
app.Use((context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return next(context);
});

if (app.Environment.IsDevelopment())
{
    app.UseDmsSwagger();
    await PrepareDevelopmentDatabaseAsync(app);
}

app.UseStaticFiles(); // the built Angular app in wwwroot
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization(); // signed-in users only, unless an action says [AllowAnonymous]
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html"); // Angular handles all other routes in the browser

app.Run();

static async Task PrepareDevelopmentDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DmsDbContext>().Database.MigrateAsync();

    var password = app.Configuration["DemoUsers:Password"];
    if (string.IsNullOrEmpty(password))
    {
        app.Logger.LogWarning("DemoUsers:Password is not set. Demo data is not created; see README.md.");
        return;
    }

    var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
    await seeder.SeedAccountsAndCategoriesAsync(password);
    await seeder.SeedDocumentsAsync();
}
