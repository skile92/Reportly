using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Reportly.Persistance;

namespace Reportly.Infrastructure;

public class ApiKeyAttribute : Attribute, IAsyncActionFilter
{
    private const string headerName = "Authorization";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.HttpContext.Request.Headers.TryGetValue(headerName, out var extractedApiKey))
        {
            context.Result = new ContentResult()
            {
                StatusCode = 401,
                Content = "API Key was not provided."
            };

            return;
        }
        
        // Validate the key against database
        var dbContext = context.HttpContext.RequestServices.GetService<ReportlyDbContext>();
        var user = await dbContext.ApplicationUsers.FirstOrDefaultAsync(x => x.ApiKey == extractedApiKey[0]);

        if (user == null || user.ValidUntil < DateTime.UtcNow)
        {            
            context.Result = new ContentResult()
            {
                StatusCode = 403,
                Content = "Unauthorized. Api key not found or expired."
            };

            return;
        }

        await next();
    }
}
