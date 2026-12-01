using System.Linq;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AdGestionHub.Services;

/// Rewrites validation messages that are declared in French on the models so that
/// English pages show English messages too. French pages are untouched, and a message
/// that is already in English simply falls through unchanged.
public sealed class LocalizedModelStateFilter(IAppLocalizer localizer) : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (!localizer.IsEnglish) return;
        foreach (var entry in context.ModelState.Where(entry => entry.Value is { Errors.Count: > 0 }))
        {
            var errors = entry.Value!.Errors;
            for (var index = 0; index < errors.Count; index++)
            {
                var error = errors[index];
                if (string.IsNullOrWhiteSpace(error.ErrorMessage)) continue;
                var translated = UiTranslation.ToEnglish(error.ErrorMessage);
                if (translated == error.ErrorMessage) continue;
                errors.RemoveAt(index);
                errors.Insert(index, error.Exception is null ? new ModelError(translated) : new ModelError(error.Exception, translated));
            }
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
