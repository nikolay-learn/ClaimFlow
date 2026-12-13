using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Api.Features.Claims;

public static class Validations
{
    public static IEnumerable<ValidationResult> ValidateNotes(this ValidationContext validationContext, string? notes, string memberName)
    {
        var rules = validationContext.GetRequiredService<IOptions<ClaimRulesOptions>>().Value;

        if (notes?.Length is not null && notes.Length > rules.MaxNotesLength)
        {
            yield return new ValidationResult($"Note is too long. Maximum: {rules.MaxNotesLength}", [memberName]);
        }
    }
}
