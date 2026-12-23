using Microsoft.AspNetCore.Mvc.Filters;

namespace Ajaia.Docs.Api.Infrastructure;

/// <summary>
/// Answers 413 to an upload that says it is too large. RequestSizeLimit alone also stops it, but
/// for form uploads MVC reports that as a vague 400.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class MaxUploadAttribute(long bytes) : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (context.HttpContext.Request.ContentLength > bytes)
        {
            throw new ApiException(StatusCodes.Status413PayloadTooLarge, "Files can be up to 1 MB.");
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
