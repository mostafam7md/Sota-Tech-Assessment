using FluentValidation;

namespace StudentCourses.Application.Common.Paging;

/// <summary>Validates <see cref="PageRequest"/> (MR-01, EC-PG-02).</summary>
public sealed class PageRequestValidator : AbstractValidator<PageRequest>
{
    public PageRequestValidator()
    {
        RuleFor(request => request.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be at least 1.");

        RuleFor(request => request.PageSize)
            .InclusiveBetween(1, PageRequest.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {PageRequest.MaxPageSize}.");

        // Without this, a huge page number overflows the SQL OFFSET ((page - 1) * pageSize) and becomes a 500.
        RuleFor(request => request.Page)
            .Must((request, page) => ((long)page - 1) * request.PageSize <= int.MaxValue)
            .When(request => request.Page >= 1 && request.PageSize is >= 1 and <= PageRequest.MaxPageSize)
            .WithMessage("Page is too large.");
    }
}
