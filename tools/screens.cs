#:package Microsoft.Playwright@1.66.1
#:property PublishAot=false

// 첫 화면을 여러 너비와 상태로 찍고, 가로로 넘치거나 찾은 결과가 첫 화면 밖으로 밀리면 알려준다.
// 웹을 켜 둔 채 실행한다: dotnet run tools/screens.cs [주소]
using Microsoft.Playwright;

var baseUrl = (args.FirstOrDefault() ?? "http://localhost:5043").TrimEnd('/') + "/";
var output = Path.GetFullPath("artifacts/screens");
Directory.CreateDirectory(output);

(int Width, int Height)[] sizes = [(320, 700), (375, 812), (768, 1024), (1440, 900), (2000, 1100), (3440, 1440)];
(string Name, string Query, bool Expanded)[] states =
[
    ("기본", "", false),
    ("조건", "?category=Fancam&member=Minami&hideCompleted=true", false),
    ("검색", "?q=glow", false),
    ("펼침", "?member=Woni&song=LOVE%20ATTACK", true),
];

using var playwright = await Playwright.CreateAsync();
// 브라우저를 따로 내려받지 않도록 윈도우에 있는 엣지를 쓴다.
await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "msedge" });

// 이어보기 줄까지 보이도록, 실제 기록과 섞이지 않는 새 브라우저에 보다 만 기록을 넣는다.
await using var api = await playwright.APIRequest.NewContextAsync();
var catalog = await (await api.GetAsync(baseUrl + "data/videos.json")).JsonAsync()
    ?? throw new InvalidDataException("영상 목록을 읽지 못했습니다.");
var watching = catalog.GetProperty("videos").EnumerateArray()
    .Where(v => v.GetProperty("type").GetString() == "Video" && v.GetProperty("durationSeconds").GetInt32() > 120)
    .Take(3)
    .Select(v => v.GetProperty("id").GetString());
var records = string.Concat(watching.Select(id =>
    $"localStorage.setItem('scenelog.watch.{id}', '{{\"positionSeconds\":60,\"completed\":false,\"updatedAt\":\"{DateTimeOffset.UtcNow:O}\"}}');"));

// 시작 화면이 목록을 가리지 않게 이미 본 것으로 해 둔다.
records += "sessionStorage.setItem('scenelog.splash', '1');";

var problems = 0;
foreach (var (width, height) in sizes)
{
    foreach (var (name, query, expanded) in states)
    {
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });
        await context.AddInitScriptAsync(records);
        var page = await context.NewPageAsync();
        await page.GotoAsync(baseUrl + query);
        await page.Locator(".card").First.WaitForAsync();
        if (expanded)
        {
            await page.Locator(".chips-toggle").ClickAsync();
            if (await page.Locator(".only-narrow").IsVisibleAsync()) await page.Locator(".only-narrow").ClickAsync();
        }
        await page.WaitForTimeoutAsync(1500);
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, $"{width}-{name}.png") });

        var overflow = await page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
        var firstCard = (await page.Locator("main .card").First.BoundingBoxAsync())!.Y;
        var isPushed = query != "" && !expanded && firstCard >= height;
        if (overflow > 0 || isPushed) problems++;
        Console.WriteLine($"{width,4} {name}: 첫 카드 {firstCard:0}/{height}"
            + (overflow > 0 ? $", 가로로 {overflow}px 넘침" : "") + (isPushed ? ", 결과가 첫 화면 밖" : ""));
    }
}

Console.WriteLine($"문제 {problems}개. 사진: {output}");
return problems == 0 ? 0 : 1;
