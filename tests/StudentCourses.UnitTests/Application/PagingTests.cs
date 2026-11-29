using StudentCourses.Application.Common.Paging;

namespace StudentCourses.UnitTests.Application;

public sealed class PageRequestValidatorTests
{
    private readonly PageRequestValidator _validator = new();

    [Fact]
    public void Defaults_are_page_1_size_20_and_valid()
    {
        var request = new PageRequest();

        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PageSize);
        Assert.Equal(0, request.Skip);
        Assert.True(_validator.Validate(request).IsValid);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(5, 20)]
    public void Accepts_in_range_values(int page, int pageSize)
    {
        Assert.True(_validator.Validate(new PageRequest(page, pageSize)).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Rejects_page_below_1(int page)
    {
        var result = _validator.Validate(new PageRequest(page, 20));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(PageRequest.Page), error.PropertyName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(101)]
    [InlineData(int.MaxValue)]
    public void Rejects_page_size_out_of_range(int pageSize)
    {
        var result = _validator.Validate(new PageRequest(1, pageSize));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(PageRequest.PageSize), error.PropertyName);
    }

    [Fact]
    public void Reports_both_fields_when_both_are_invalid()
    {
        var result = _validator.Validate(new PageRequest(0, 0));

        Assert.Equal(
            [nameof(PageRequest.Page), nameof(PageRequest.PageSize)],
            result.Errors.Select(e => e.PropertyName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Rejects_page_whose_offset_would_overflow()
    {
        var result = _validator.Validate(new PageRequest(int.MaxValue, 100));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(PageRequest.Page), error.PropertyName);
        Assert.Equal("Page is too large.", error.ErrorMessage);
    }

    [Fact]
    public void Accepts_largest_page_whose_offset_fits()
    {
        var largest = (int.MaxValue / 100) + 1; // (largest - 1) * 100 <= int.MaxValue

        Assert.True(_validator.Validate(new PageRequest(largest, 100)).IsValid);
        Assert.False(_validator.Validate(new PageRequest(largest + 1, 100)).IsValid);
    }

    [Theory]
    [InlineData(1, 20, 0)]
    [InlineData(2, 10, 10)]
    [InlineData(3, 25, 50)]
    public void Skip_is_rows_before_the_page(int page, int pageSize, int expected)
    {
        Assert.Equal(expected, new PageRequest(page, pageSize).Skip);
    }
}

public sealed class PagedResponseTests
{
    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(1, 10, 1)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    [InlineData(25, 10, 3)]
    [InlineData(30, 10, 3)]
    [InlineData(int.MaxValue, 100, 21474837)]
    public void TotalPages_rounds_up(int totalCount, int pageSize, int expected)
    {
        var response = new PagedResponse<string>([], 1, pageSize, totalCount);

        Assert.Equal(expected, response.TotalPages);
    }

    [Fact]
    public void For_copies_paging_from_request()
    {
        var response = PagedResponse<string>.For(new PageRequest(2, 10), ["a", "b"], 25);

        Assert.Equal(["a", "b"], response.Items);
        Assert.Equal(2, response.Page);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(25, response.TotalCount);
        Assert.Equal(3, response.TotalPages);
    }

    [Fact]
    public void Page_beyond_last_is_valid_and_empty()
    {
        var response = PagedResponse<string>.For(new PageRequest(9, 10), [], 25);

        Assert.Empty(response.Items);
        Assert.Equal(3, response.TotalPages);
    }

    [Fact]
    public void Rejects_invalid_construction()
    {
        Assert.Throws<ArgumentNullException>(() => new PagedResponse<string>(null!, 1, 10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PagedResponse<string>([], 0, 10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PagedResponse<string>([], 1, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PagedResponse<string>([], 1, 10, -1));
    }
}
