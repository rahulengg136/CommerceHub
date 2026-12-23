using CommerceHub.AspNetCore.Errors;
using CommerceHub.AspNetCore.Filters;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace CommerceHub.AspNetCore;

public static class CommerceHubExceptionHandlingExtensions
{
    public static IServiceCollection AddCommerceHubExceptionHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<CommerceHubGlobalExceptionHandler>();

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var problem = CommerceHubProblemDetailsFactory.CreateValidation(
                    context.HttpContext,
                    context.ModelState
                        .Where(entry => entry.Value?.Errors.Count > 0)
                        .ToDictionary(
                            entry => entry.Key,
                            entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray()));

                return new BadRequestObjectResult(problem)
                {
                    ContentTypes = { "application/problem+json" },
                };
            };
        });

        services.Configure<MvcOptions>(options => options.Filters.Add<ProblemDetailsResultFilter>());

        return services;
    }

    public static WebApplication UseCommerceHubExceptionHandling(this WebApplication app)
    {
        app.UseExceptionHandler(_ => { });
        app.UseStatusCodePages(async statusContext =>
        {
            var response = statusContext.HttpContext.Response;
            if (response.HasStarted || response.StatusCode != StatusCodes.Status404NotFound)
            {
                return;
            }

            var problem = CommerceHubProblemDetailsFactory.Create(
                statusContext.HttpContext,
                StatusCodes.Status404NotFound,
                "Not Found",
                "The requested endpoint or resource was not found.");

            await CommerceHubProblemDetailsFactory.WriteAsync(statusContext.HttpContext, problem);
        });

        return app;
    }
}