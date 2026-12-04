using Medical.Application.Common;

namespace Medical.Application.Tests.Common;

public sealed class PageRequestTests
{
    [Theory]
    [InlineData(0, PageRequest.DefaultPageSize)]
    [InlineData(-5, PageRequest.DefaultPageSize)]
    [InlineData(10, 10)]
    [InlineData(1000, PageRequest.MaxPageSize)]
    public void Constructor_AnyPageSize_IsCoercedIntoTheAllowedRange(int requested, int expected)
    {
        var page = new PageRequest(requested, null);

        Assert.Equal(expected, page.PageSize);
    }

    [Fact]
    public void Constructor_BlankToken_MeansFirstPage()
    {
        var page = new PageRequest(10, "  ");

        Assert.Null(page.PageToken);
    }
}
