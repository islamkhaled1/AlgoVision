using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Options;
using AlgoVision.Services;
using AlgoVision.Services.Interfaces;
using AlgoVision.ViewModels;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddOptions<CoinChangeOptions>()
    .Bind(builder.Configuration.GetSection(CoinChangeOptions.SectionName))
    .Validate(
        o => o.MaxAmount >= 0 && o.MaxDenominations > 0 && o.MaxDenominationValue > 0,
        "CoinChange configuration must define non-negative MaxAmount and positive MaxDenominations and MaxDenominationValue.")
    .ValidateOnStart();

builder.Services.AddScoped<ICoinChangeService, CoinChangeService>();

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.SuppressXFrameOptionsHeader = true;
});

var app = builder.Build();

// Ensure security headers are attached to every response, including error responses.
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        IHeaderDictionary headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        return Task.CompletedTask;
    });

    await next();
});

// Safe global JSON 500 error handling without stack trace exposure for API/Execute endpoints.
app.UseWhen(
    IsJsonApiPath,
    branch =>
    {
        branch.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json; charset=utf-8";

                var payload = new ApiErrorResponseViewModel
                {
                    Status = "ServerError",
                    Message = "An unexpected error occurred while processing the request.",
                    RequestId = Activity.Current?.Id ?? context.TraceIdentifier
                };

                await context.Response.WriteAsJsonAsync(payload);
            });
        });
    });

// Safe HTML error page handling in non-development environments.
if (!app.Environment.IsDevelopment())
{
    app.UseWhen(
        context => !IsJsonApiPath(context),
        branch =>
        {
            branch.UseExceptionHandler("/CoinChange/Error");
        });

    app.UseHsts();
}

app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Query.ContainsKey("v"))
        {
            ctx.Context.Response.Headers["Cache-Control"] = "public, max-age=31536000, immutable";
        }
        else
        {
            ctx.Context.Response.Headers["Cache-Control"] = "public, max-age=86400";
        }
    }
});
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=CoinChange}/{action=Index}/{id?}");

app.Run();

static bool IsJsonApiPath(HttpContext context) =>
    context.Request.Path.StartsWithSegments("/CoinChange/Execute", StringComparison.OrdinalIgnoreCase) ||
    context.Request.Path.StartsWithSegments("/CoinChange/Health", StringComparison.OrdinalIgnoreCase) ||
    context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);

public partial class Program
{
}
