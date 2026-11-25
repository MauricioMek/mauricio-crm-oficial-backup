using M2K.Application.Common.Models;

namespace M2K.UnitTests.Application;

public class PagedResultTests
{
    [Fact]
    public void PagedRequest_ClampsPageSize_WhenExceedsMaximum()
    {
        var request = new PagedRequest { PageSize = 500, PageNumber = 2 };

        Assert.Equal(100, request.PageSize);
        Assert.Equal(2, request.PageNumber);
        Assert.Equal(100, request.Skip);
        Assert.Equal(100, request.Take);
    }

    [Fact]
    public void PagedRequest_DefaultsToPositivePageNumber_WhenGivenZeroOrNegative()
    {
        var request = new PagedRequest { PageNumber = -5, PageSize = -10 };

        Assert.Equal(1, request.PageNumber);
        Assert.Equal(20, request.PageSize);
        Assert.Equal(0, request.Skip);
        Assert.Equal(20, request.Take);
    }

    [Fact]
    public void PagedResult_CalculatesTotalPagesAndNavigationCorrectly()
    {
        var items = new List<string> { "item1", "item2", "item3" };
        var paged = new PagedResult<string>(items, totalCount: 25, pageNumber: 2, pageSize: 10);

        Assert.Equal(3, paged.TotalPages);
        Assert.True(paged.HasPreviousPage);
        Assert.True(paged.HasNextPage);
        Assert.Equal(3, paged.Items.Count);
    }

    [Fact]
    public void PagedResult_Empty_HasZeroTotalAndNoNextOrPrevious()
    {
        var empty = PagedResult<int>.Empty(pageNumber: 1, pageSize: 10);

        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalCount);
        Assert.Equal(0, empty.TotalPages);
        Assert.False(empty.HasPreviousPage);
        Assert.False(empty.HasNextPage);
    }
}
