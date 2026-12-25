using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SceneLog.Core;

namespace SceneLog.Web.Pages;

public sealed partial class Home
{
    private const int RecentPreviewCount = 8;
    private const int PageSize = 48;

    private VideoCatalog? _catalog;
    private bool _failed;
    private VideoFilter _filter = new();

    private IReadOnlyList<VideoCategory> _categories = [];
    private IReadOnlyList<VideoSource> _sources = [];
    private Dictionary<VideoCategory, int> _categoryCounts = [];
    private int _categoryTotal;

    private IReadOnlyList<Video> _recent = [];
    private IReadOnlyList<Video> _all = [];
    private int _recentLimit = RecentPreviewCount;
    private int _allLimit = PageSize;

    private ElementReference _sentinel;
    private DotNetObjectReference<Home>? _self;
    private IJSObjectReference? _module;
    private IJSObjectReference? _scroll;
    private bool _listChanged;

    private bool HasFilter => _filter != new VideoFilter();

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _failed = false;
        try
        {
            var catalog = await Http.GetFromJsonAsync("data/videos.json", CatalogJsonContext.Default.VideoCatalog)
                ?? throw new JsonException("영상 목록이 비어 있습니다.");
            _categories = [.. catalog.Videos.SelectMany(v => v.Categories).Distinct().Order()];
            _sources = [.. catalog.Videos.Select(v => v.Source).Distinct().Order()];
            _catalog = catalog;
            Apply(_filter);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException)
        {
            _failed = true;
        }
    }

    private void Apply(VideoFilter filter)
    {
        _filter = filter;
        if (_catalog is null) return;

        var candidates = _catalog.Videos.Where(filter.MatchesExceptCategory).ToList();
        _categoryTotal = candidates.Count;
        _categoryCounts = candidates.SelectMany(v => v.Categories).CountBy(c => c).ToDictionary();

        var now = DateTimeOffset.UtcNow;
        _all = [.. candidates.Where(filter.Matches)];
        _recent = [.. _all.Where(v => KoreanTime.IsRecent(v.PublishedAt, now))];
        _recentLimit = RecentPreviewCount;
        ResetAllLimit();
    }

    private void ResetAllLimit()
    {
        _allLimit = PageSize;
        _listChanged = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_catalog is null || !_listChanged) return;
        _listChanged = false;

        if (_self is null)
        {
            _self = DotNetObjectReference.Create(this);
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/infinite-scroll.js");
            _scroll = await _module.InvokeAsync<IJSObjectReference>("observe", _sentinel, _self);
        }
        else if (_scroll is not null)
        {
            await _scroll.InvokeVoidAsync("refresh");
        }
    }

    /// <summary>목록 끝이 가까워지면 호출된다. 더 보여줄 영상이 남았는지 돌려준다.</summary>
    [JSInvokable]
    public bool LoadMore()
    {
        if (_allLimit >= _all.Count) return false;
        _allLimit += PageSize;
        StateHasChanged();
        return _allLimit < _all.Count;
    }

    private static string Pressed(bool value) => value ? "true" : "false";

    private static T? Parse<T>(ChangeEventArgs e) where T : struct, Enum =>
        Enum.TryParse<T>(e.Value as string, out var value) ? value : null;

    public async ValueTask DisposeAsync()
    {
        if (_scroll is not null)
        {
            await _scroll.InvokeVoidAsync("dispose");
            await _scroll.DisposeAsync();
        }
        if (_module is not null) await _module.DisposeAsync();
        _self?.Dispose();
    }
}
