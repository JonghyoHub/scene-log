using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using SceneLog.Core;
using SceneLog.Web.Services;

namespace SceneLog.Web.Pages;

public sealed partial class Home
{
    private VideoCatalog? _catalog;
    private bool _failed;

    private IReadOnlyList<VideoCategory> _categories = [];
    private IReadOnlyList<VideoSource> _sources = [];
    private Dictionary<VideoCategory, int> _categoryCounts = [];
    private int _categoryTotal;

    private IReadOnlyList<Video> _recent = [];
    private IReadOnlyList<Video> _all = [];
    private int _recentBingeCount;
    private int _allBingeCount;

    private ElementReference _sentinel;
    private DotNetObjectReference<Home>? _self;
    private IJSObjectReference? _module;
    private IJSObjectReference? _scroll;
    private IDisposable? _leaving;
    private bool _listChanged;

    private bool HasFilter => State.Filter != new VideoFilter();

    private bool FavoritesOnly => State.Filter.FavoriteIds is not null;

    protected override Task OnInitializedAsync()
    {
        Favorites.Changed += OnFavoriteChanged;
        _leaving = Navigation.RegisterLocationChangingHandler(RememberScroll);
        return LoadAsync();
    }

    private ValueTask RememberScroll(LocationChangingContext context)
    {
        State.ScrollY = ((IJSInProcessRuntime)JS).GetValue<double>("scrollY");
        return ValueTask.CompletedTask;
    }

    private async Task LoadAsync()
    {
        _failed = false;
        var catalog = await Catalogs.GetAsync();
        if (catalog is null)
        {
            _failed = true;
            return;
        }

        Watches.Reload();
        Favorites.Reload();
        _categories = [.. catalog.Videos.SelectMany(v => v.Categories).Distinct().Order()];
        _sources = [.. catalog.Videos.Select(v => v.Source).Distinct().Order()];
        _catalog = catalog;
        Filter();
        _listChanged = true;
    }

    private void Apply(VideoFilter filter)
    {
        State.Filter = filter;
        if (_catalog is null) return;

        Filter();
        State.RecentLimit = ListState.RecentPreviewCount;
        ResetAllLimit();
    }

    private void ToggleFavoritesOnly() =>
        Apply(State.Filter with { FavoriteIds = FavoritesOnly ? null : Favorites.Ids });

    private void OnFavoriteChanged(string videoId)
    {
        if (!FavoritesOnly) return;
        Filter();
        StateHasChanged();
    }

    private void Filter()
    {
        var filter = State.Filter;
        var candidates = _catalog!.Videos.Where(filter.MatchesExceptCategory).ToList();
        _categoryTotal = candidates.Count;
        _categoryCounts = candidates.SelectMany(v => v.Categories).CountBy(c => c).ToDictionary();

        var now = DateTimeOffset.UtcNow;
        _all = [.. candidates.Where(filter.Matches)];
        _recent = [.. _all.Where(v => KoreanTime.IsRecent(v.PublishedAt, now))];
        CountBinge();
    }

    private void CountBinge()
    {
        _recentBingeCount = Unwatched(CreateBinge(recentOnly: true, oldestFirst: true)).Count();
        _allBingeCount = Unwatched(CreateBinge(recentOnly: false, oldestFirst: true)).Count();
    }

    private Binge CreateBinge(bool recentOnly, bool oldestFirst) =>
        new(new VideoList(State.Filter, recentOnly, oldestFirst), Settings.BingeShorts);

    private IEnumerable<Video> Unwatched(Binge binge) => binge.Remaining(
        _catalog!.Videos, id => Watches.GetStatus(id) == WatchStatus.Completed, DateTimeOffset.UtcNow);

    private void ChangeBingeShorts(bool include)
    {
        Settings.BingeShorts = include;
        CountBinge();
    }

    private void StartBinge(bool recentOnly, bool oldestFirst)
    {
        var binge = CreateBinge(recentOnly, oldestFirst);
        if (Unwatched(binge).FirstOrDefault() is not { } first) return;
        History.Start();
        Navigation.NavigateTo(WatchUrl.For(Navigation, first.Id, binge));
    }

    private void ChangeAllSort(bool oldestFirst)
    {
        State.AllOldestFirst = oldestFirst;
        ResetAllLimit();
    }

    private void ResetAllLimit()
    {
        State.AllLimit = ListState.PageSize;
        _listChanged = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_catalog is null || !_listChanged) return;
        _listChanged = false;

        if (_self is null)
        {
            await JS.InvokeVoidAsync("scrollTo", 0, State.ScrollY);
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
        if (State.AllLimit >= _all.Count) return false;
        State.AllLimit += ListState.PageSize;
        StateHasChanged();
        return State.AllLimit < _all.Count;
    }

    private static string Pressed(bool value) => value ? "true" : "false";

    private static T? Parse<T>(ChangeEventArgs e) where T : struct, Enum =>
        Enum.TryParse<T>(e.Value as string, out var value) ? value : null;

    public async ValueTask DisposeAsync()
    {
        _leaving?.Dispose();
        Favorites.Changed -= OnFavoriteChanged;
        if (_scroll is not null)
        {
            await _scroll.InvokeVoidAsync("dispose");
            await _scroll.DisposeAsync();
        }
        if (_module is not null) await _module.DisposeAsync();
        _self?.Dispose();
    }
}
