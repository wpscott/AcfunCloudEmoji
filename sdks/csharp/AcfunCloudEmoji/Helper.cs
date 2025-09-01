using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AcfunCloudEmoji;

/// <summary>
/// 表示 AcFun 文章列表的结构。
/// </summary>
public class ArticleList
{
    /// <summary>
    /// 文章列表的 HTML 内容。
    /// </summary>
    [JsonPropertyName("html")]
    public string Html { get; init; }

    // /// <summary>
    // /// 文章列表相关的 JavaScript 文件。
    // /// </summary>
    // [JsonPropertyName("js")] public string[] Js { get; init; }

    // /// <summary>
    // /// 文章列表相关的 CSS 文件。
    // /// </summary>
    // [JsonPropertyName("css")] public string[] Css { get; init; }

    // /// <summary>
    // /// 文章列表相关的样式。
    // /// </summary>
    // [JsonPropertyName("styles")] public string[] Styles { get; init; }

    // /// <summary>
    // /// 文章列表相关的脚本。
    // /// </summary>
    // [JsonPropertyName("scripts")] public string[] Scripts { get; init; }
}

/// <summary>
/// 表示云端表情包的数据结构。
/// </summary>
public class CloudEmoji
{
    /// <summary>
    /// 用户 ID。
    /// </summary>
    [JsonPropertyName("uid")]
    public required string Uid { get; init; }

    /// <summary>
    /// 生成表情包的时间。
    /// </summary>
    [JsonPropertyName("time")]
    public required DateTimeOffset Time { get; init; }

    /// <summary>
    /// 生成表情包时的 Unix 时间戳。
    /// </summary>
    [JsonPropertyName("timestamp")]
    public required long Timestamp { get; init; }

    /// <summary>
    /// 表情名称与图片 URL 的对应关系字典。
    /// </summary>
    [JsonPropertyName("emotions")]
    public required Dictionary<string, string> Emotions { get; init; }
}

/// <summary>
/// JSON 序列化上下文，用于生成 ArticleList 和 CloudEmoji 类型的序列化元数据。
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, ReadCommentHandling = JsonCommentHandling.Skip)]
[JsonSerializable(typeof(ArticleList))]
[JsonSerializable(typeof(CloudEmoji))]
public partial class JsonSerializationContext : JsonSerializerContext
{
}

public static partial class Helper
{
    /// <summary>
    /// 获取指定用户文章列表的 URL 模板。
    /// </summary>
    private const string ArticleListUrl =
        "https://www.acfun.cn/u/{0}?quickViewId=ac-space-article-list&ajaxpipe=1&type=article&order=newest&page=1&pageSize={1}&t={2}&reqId={3}";

    /// <summary>
    /// 访问文章的基础 URL。
    /// </summary>
    private const string ArticleUrl = "https://www.acfun.cn/a/{0}";

    /// <summary>
    /// 用于 HTTP 请求的共享 <see cref="HttpClient"/> 实例。
    /// </summary>
    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders =
        {
            {
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36"
            }
        }
    };

    /// <summary>
    /// 用于 JSON 序列化和反序列化的默认 <see cref="JsonSerializerOptions"/>。
    /// </summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// 异步获取指定用户 ID 的文章列表 HTML。
    /// </summary>
    /// <param name="uid">用户 ID。</param>
    /// <returns>文章列表的 HTML 字符串，未找到或出错时返回 <c>null</c>。</returns>
    public static async Task<string?> GetArticleListAsync(string uid)
    {
        // 如果用户 ID 为空或仅包含空白字符，则返回 null
        if (string.IsNullOrWhiteSpace(uid)) return null;

        // 获取当前 UTC 时间的 Unix 时间戳
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        // 发送 HTTP GET 请求获取文章列表
        var response = await Http.GetAsync(string.Format(ArticleListUrl, uid, 100, timestamp, 1));
        // 如果请求失败，则返回 null
        if (!response.IsSuccessStatusCode) return null;

        // 反序列化响应内容为 ArticleList 对象
        var articleListJson = await JsonSerializer.DeserializeAsync(await response.Content.ReadAsStreamAsync(),
            JsonSerializationContext.Default.ArticleList);
        // 返回文章列表的 HTML 字符串
        return articleListJson?.Html;
    }

    /// <summary>
    /// 从提供的 HTML 字符串中提取文章 ID。
    /// </summary>
    /// <param name="htmlString">要搜索的 HTML 字符串。</param>
    /// <returns>找到的文章 ID，否则返回空字符串。</returns>
    public static string GetArticleId(string htmlString)
    {
        // 使用正则表达式匹配文章链接，提取文章 ID
        var m = CreateEmojiArticleRegex().Match(htmlString);
        // 如果未匹配到，则返回空字符串；否则返回文章 ID
        return !m.Success ? string.Empty : m.Groups[1].Value;
    }

    /// <summary>
    /// 异步获取指定文章 ID 的文章 HTML 内容。
    /// </summary>
    /// <param name="acId">文章 ID。</param>
    /// <returns>文章的 HTML 内容，未找到或出错时返回 <c>null</c>。</returns>
    public static async Task<string?> GetArticleAsync(string acId)
    {
        // 如果文章 ID 为空，则返回 null
        if (string.IsNullOrEmpty(acId)) return null;

        // 发送 HTTP GET 请求获取文章内容
        var response = await Http.GetAsync(string.Format(ArticleUrl, acId));
        // 如果请求失败，则返回 null
        if (!response.IsSuccessStatusCode) return null;
        // 返回文章的 HTML 内容
        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>
    /// 解析文章 HTML，提取主要内容并移除无关标签。
    /// </summary>
    /// <param name="articleHtml">文章的 HTML 内容。</param>
    /// <returns>清理后的文章内容，未找到时返回空字符串。</returns>
    public static string ParseArticle(string? articleHtml)
    {
        // 如果文章 HTML 内容为空，则返回空字符串
        if (string.IsNullOrEmpty(articleHtml)) return string.Empty;

        // 使用正则表达式匹配文章内容
        var contentMatch = CreateArticleContentRegex().Match(articleHtml);
        // 如果未匹配到内容，则返回空字符串
        if (!contentMatch.Success) return string.Empty;
        // 获取原始内容
        var rawContent = contentMatch.Groups[2].Value;
        // 移除 p、span 等标签干扰，仅保留 img 标签
        return CreateTagRemoveRegex().Replace(rawContent, "");
    }

    /// <summary>
    /// 解析内容并提取表情名称与 URL 的对应关系。
    /// </summary>
    /// <param name="content">要解析的内容字符串。</param>
    /// <returns>表情名称到 URL 的字典。</returns>
    public static Dictionary<string, string> ParseContent(string content)
    {
        // 创建一个用于存储表情名称与 URL 的字典
        var dict = new Dictionary<string, string>();

        // 如果内容为空，则直接返回空字典
        if (string.IsNullOrEmpty(content)) return dict;

        // 获取用于提取表情图片及名称的正则表达式
        var pattern = CreateImageExtractRegex();

        // 遍历所有匹配到的表情图片
        foreach (Match match in pattern.Matches(content))
        {
            // 获取表情名称
            var name = match.Groups[1].Value;
            // 获取图片 URL，并将 &amp; 替换为 &
            var url = match.Groups[2].Value.Replace("&amp;", "&");
            // 将表情名称与 URL 添加到字典中，格式为 [表情名]:url
            dict.TryAdd($"[{name}]", url);
        }

        // 返回表情名称与 URL 的字典
        return dict;
    }

    /// <summary>
    /// 获取用户直播间表情包的标准化 JSON 字符串。
    /// </summary>
    /// <param name="uid">用户 ID。</param>
    /// <returns>表示用户表情包的 JSON 字符串。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="uid"/> 为空或仅包含空白字符时抛出。</exception>
    public static async Task<string> GetEmotionsJsonAsync(string uid)
    {
        // 检查 uid 是否为空或仅包含空白字符，若是则抛出异常
        if (string.IsNullOrWhiteSpace(uid))
            throw new ArgumentException("uid 不能为空");

        // 1. 获取指定用户的文章列表 HTML
        var htmlString = await GetArticleListAsync(uid);
        // 如果未获取到 HTML，则返回空表情 JSON
        if (string.IsNullOrWhiteSpace(htmlString)) return BuildJson(uid, []);

        // 2. 从 HTML 中提取文章 ID
        var acId = GetArticleId(htmlString);
        // 如果未找到文章 ID，则返回空表情 JSON
        if (string.IsNullOrEmpty(acId)) return BuildJson(uid, []);

        // 3. 获取指定文章的 HTML 内容
        var articleHtml = await GetArticleAsync(acId);

        // 3.1 解析文章 HTML，提取主要内容
        var content = ParseArticle(articleHtml);

        // 4. 解析内容，提取表情名称与 URL 的对应关系
        var emojis = ParseContent(content);

        // 构建并返回表情包的 JSON 字符串
        return BuildJson(uid, emojis);
    }

    /// <summary>
    /// 根据指定的用户 ID 和表情字典构建 JSON 字符串。
    /// </summary>
    /// <param name="uid">用户 ID。</param>
    /// <param name="emotions">表情名称与 URL 的字典。</param>
    /// <returns>表示表情数据的 JSON 字符串。</returns>
    private static string BuildJson(string uid, Dictionary<string, string> emotions)
    {
        // 获取当前 UTC 时间
        var now = DateTimeOffset.UtcNow;
        // 构建 CloudEmoji 对象，包含用户 ID、时间戳和表情字典
        var emoji = new CloudEmoji
        {
            Uid = uid, // 用户 ID
            Time = now, // 当前时间
            Timestamp = now.ToUnixTimeSeconds(), // 当前时间的 Unix 时间戳
            Emotions = emotions // 表情名称与 URL 的字典
        };
        // 序列化为 JSON 字符串并返回
        return JsonSerializer.Serialize(emoji, JsonSerializationContext.Default.CloudEmoji);
    }

    /// <summary>
    /// 创建用于匹配表情文章链接的正则表达式。
    /// </summary>
    /// <returns>用于匹配表情文章链接的 <see cref="Regex"/> 实例。</returns>
    [GeneratedRegex("""<a[^>]*\shref="/a/(ac\d+)"[^>]*title=["'][^"']*直播间表情""")]
    private static partial Regex CreateEmojiArticleRegex();

    /// <summary>
    /// 创建用于提取文章内容的正则表达式。
    /// </summary>
    /// <returns>用于提取文章内容的 <see cref="Regex"/> 实例。</returns>
    [GeneratedRegex("""
                    "content":(\s?)"(.*?)(?<!\\)"
                    """)]
    private static partial Regex CreateArticleContentRegex();

    /// <summary>
    /// 创建用于移除除 img 外标签的正则表达式。
    /// </summary>
    /// <returns>用于移除除 img 外标签的 <see cref="Regex"/> 实例。</returns>
    [GeneratedRegex(@"<(?!img\b)[^>]+>")]
    private static partial Regex CreateTagRemoveRegex();

    /// <summary>
    /// 创建用于提取表情图片及名称的正则表达式。
    /// </summary>
    /// <returns>用于提取表情图片及名称的 <see cref="Regex"/> 实例。</returns>
    [GeneratedRegex("""\[(.*?)\].*?<img[^>]*\s+src=\\["\']([^"\']+)\\["\']""", RegexOptions.Singleline)]
    private static partial Regex CreateImageExtractRegex();
}