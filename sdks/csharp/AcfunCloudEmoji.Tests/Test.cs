using static AcfunCloudEmoji.Helper;

namespace AcfunCloudEmoji.Tests;

public class Test
{
    [Theory]
    [InlineData("10845128")]
    public async Task SimpleTest(string uid)
    {
        var emojis = await GetEmotionsJsonAsync(uid);

        Assert.NotEmpty(emojis);
    }

    [Theory]
    [InlineData("")]
    public async Task SimpleBadTest(string uid)
    {
        await Assert.ThrowsAsync<ArgumentException>(async () => await GetEmotionsJsonAsync(uid));
    }

    [Theory]
    [InlineData("10845128")]
    public async Task FullTest(string uid)
    {
        var htmlString = await GetArticleListAsync(uid);

        Assert.NotNull(htmlString);
        Assert.NotEmpty(htmlString);

        var acId = GetArticleId(htmlString);
        Assert.NotEmpty(acId);

        var articleHtml = await GetArticleAsync(acId);
        Assert.NotNull(articleHtml);
        Assert.NotEmpty(articleHtml);

        var content = ParseArticle(articleHtml);
        Assert.NotEmpty(content);

        var emojis = ParseContent(content);
        Assert.NotEmpty(emojis);
    }

    [Theory]
    [InlineData("10845128")]
    public async Task TestParseArticleList(string uid)
    {
        var articleList = await GetArticleListAsync(uid);

        Assert.NotNull(articleList);
        Assert.NotEmpty(articleList);

        var acId = GetArticleId(articleList);

        Assert.NotEmpty(acId);
    }

    [Theory]
    [InlineData("1438120")]
    public async Task TestParseBadArticleList(string uid)
    {
        var articleList = await GetArticleListAsync(uid);

        Assert.NotNull(articleList);
        Assert.NotEmpty(articleList);

        var acId = GetArticleId(articleList);

        Assert.Empty(acId);
    }

    [Theory]
    [InlineData("ac47756774")]
    public async Task TestParseArticle(string acId)
    {
        var article = await GetArticleAsync(acId);

        Assert.NotNull(article);
        Assert.NotEmpty(article);

        var content = ParseArticle(article);

        Assert.NotEmpty(content);

        var emojis = ParseContent(content);
        Assert.NotEmpty(emojis);
    }

    [Theory]
    [InlineData("ac35719658")]
    public async Task TestParseBadArticle(string acId)
    {
        var article = await GetArticleAsync(acId);

        Assert.NotNull(article);
        Assert.NotEmpty(article);

        var content = ParseArticle(article);

        Assert.NotEmpty(content);

        var emojis = ParseContent(content);
        Assert.Empty(emojis);
    }
}