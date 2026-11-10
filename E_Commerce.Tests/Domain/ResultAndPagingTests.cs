using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Queries.GetProducts;
using E_Commerce.Domain.Common;

namespace E_Commerce.Tests.Domain;

public class ResultTests
{
    [Fact]
    public void Value_and_error_convert_implicitly()
    {
        Result<int> ok = 5;
        Result<int> failed = Error.NotFound("X.NotFound", "missing");

        Assert.True(ok.IsSuccess);
        Assert.Equal(5, ok.Value);
        Assert.True(failed.IsFailure);
        Assert.Equal(ErrorType.NotFound, failed.FirstError.ErrorType);
    }

    [Fact]
    public void Reading_the_value_of_a_failure_throws()
    {
        Result<int> failed = Error.Failure();
        Assert.Throws<InvalidOperationException>(() => failed.Value);
    }

    [Fact]
    public void Unauthorized_error_has_the_unauthorized_type()
    {
        // The old code returned ErrorType.Failure here (→ HTTP 500 instead of 401).
        Assert.Equal(ErrorType.Unauthorized, Error.Unauthorized().ErrorType);
    }
}

public class PagingTests
{
    [Fact]
    public void Page_size_and_index_are_clamped()
    {
        var query = new GetProductsQuery { PageIndex = -4, PageSize = 10_000 };
        Assert.Equal(1, query.PageIndex);
        Assert.Equal(PagedQuery.MaxPageSize, query.PageSize);
    }

    [Theory]
    [InlineData(0, 10, 0, false)]
    [InlineData(25, 10, 3, true)]
    [InlineData(30, 10, 3, true)]
    public void Paginated_result_computes_total_pages(int total, int size, int expectedPages, bool hasNextFromFirstPage)
    {
        var page = new PaginatedResult<int>([], total, 1, size);
        Assert.Equal(expectedPages, page.TotalPages);
        Assert.Equal(hasNextFromFirstPage, page.HasNextPage);
        Assert.False(page.HasPreviousPage);
    }

    [Theory]
    [InlineData(12.345, 1235)] // rounds half away from zero
    [InlineData(10, 1000)]
    public void Money_is_converted_to_minor_units_once(decimal amount, long expected)
    {
        Assert.Equal(expected, Money.ToMinorUnits(amount));
    }
}
