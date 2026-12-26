using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using SceneLog.Core;
using SceneLog.Web.Components;
using SceneLog.Web.Services;

namespace SceneLog.Web.Pages;

public sealed partial class Home
{
    private const int CollapsedCategoryCount = 4;
    private const int ShortsPreviewCount = 20;

    // 검색어를 칠 때마다 주소를 바꾸면 막는 브라우저가 있어서 잠시 모은다.
    private static readonly TimeSpan UrlDelay = TimeSpan.FromMilliseconds(300);

    [SupplyParameterFromQuery(Name = "category")] public string? Category { get; set; }
    [SupplyParameterFromQuery(Name = "member")] public string? Member { get; set; }
    [SupplyParameterFromQuery(Name = "song")] public string? Song { get; set; }
    [SupplyParameterFromQuery(Name = "type")] public string? Type { get; set; }
    [SupplyParameterFromQuery(Name = "source")] public string? Source { get; set; }
    [SupplyParameterFromQuery(Name = "q")] public string? Search { get; set; }
    [SupplyParameterFromQuery(Name = "favorites")] public bool InFavorites { get; set; }
    [SupplyParameterFromQuery(Name = "hideCompleted")] public bool HideCompleted { get; set; }
    [SupplyParameterFromQuery(Name = "recentOldest")] public bool RecentOldestFirst { get; set; }
    [SupplyParameterFromQuery(Name = "oldest")] public bool AllOldestFirst { get; set; }

    private VideoCatalog? _catalog;
    private bool _failed;

    private IReadOnlyList<VideoCategory> _categories = [];
    private IReadOnlyList<VideoSource> _sources = [];
    private IReadOnlyList<string> _songs = [];
    private Dictionary<VideoCategory, int> _categoryCounts = [];
    private int _categoryTotal;

    /// <summary>숨긴 영상을 뺀 전체 영상.</summary>
    private IReadOnlyList<Video> _visible = [];
    private IReadOnlyList<Video> _recent = [];
    private IReadOnlyList<Video> _all = [];

    /// <summary>한 줄로 따로 보여주는 쇼츠. 유형을 골랐으면 비어 있다.</summary>
    private IReadOnlyList<Video> _shorts = [];

    /// <summary>조건을 고르면 찾는 데 방해되지 않게 숨긴다.</summary>
    private IReadOnlyList<(Video Video, int YearsAgo)> _onThisDay = [];
    private DateTimeOffset _today;

    /// <summary>보다 만 영상. 고른 조건과 상관없이 보여준다.</summary>
    private IReadOnlyList<Video> _watching = [];
    private BingeDialog? _bingeDialog;

    /// <summary>좁은 화면에서 접어 둔 조건을 펼쳤는지.</summary>
    private bool _showMore;

    private ElementReference _filters;
    private ElementReference _sentinel;
    private DotNetObjectReference<Home>? _self;
    private IJSObjectReference? _module;
    private IJSObjectReference? _scroll;
    private IJSObjectReference? _scrollModule;
    private IDisposable? _leaving;
    private bool _listChanged;
    private string? _justHidden;
    private int _urlChanges;

    /// <summary>화면에 마지막으로 반영한 주소. 뒤로 가기로 바뀐 것인지 구분한다.</summary>
    private string? _shownUrl;
    private double? _scrollTo;
    private bool _showFilters;
    private bool _disposed;

    /// <summary>접었을 때는 앞쪽 몇 개만 보여주되, 고른 카테고리는 늘 남긴다.</summary>
    private IEnumerable<VideoCategory> ShownCategories => Settings.ShowAllCategories
        ? _categories
        : _categories.Where((category, i) => i < CollapsedCategoryCount || category == State.Filter.Category);

    private bool HasFilter => State.Filter != new VideoFilter();

    /// <summary>접어 둔 조건에서 고른 개수. 이름까지 적으면 좁은 화면에서 버튼이 두 줄로 밀린다.</summary>
    private int FoldedCount =>
        new object?[] { State.Filter.Member, State.Filter.Song, State.Filter.Type, State.Filter.Source }.Count(v => v is not null);

    /// <summary>쇼츠 모두 보기에서 다른 조건은 고르지 않은 상태. 돌아가는 버튼이 따로 있다.</summary>
    private bool IsAllShorts => ShortsOnly && !(State.Filter with { Type = null }).IsSearching;

    private string SearchLabel => Labels.For(State.Filter with { CompletedIds = null });

    private bool ShortsOnly => State.Filter.Type == VideoType.Short;

    private bool FavoritesOnly => State.Filter.FavoriteIds is not null;

    private bool HidesCompleted => State.Filter.CompletedIds is not null;

    protected override Task OnInitializedAsync()
    {
        Favorites.Toggled += OnFavoriteToggled;
        Hidden.Toggled += OnHiddenToggled;
        Sync.Received += Refresh;
        _shownUrl = Navigation.Uri;
        RestoreFromUrl();
        _leaving = Navigation.RegisterLocationChangingHandler(RememberScroll);
        return LoadAsync();
    }

    /// <summary>주소에 조건이 있으면 그것을 따르고, 없으면 영상을 보러 가기 전에 고른 조건을 주소에 다시 담는다.</summary>
    private void RestoreFromUrl()
    {
        var hasQuery = Navigation.ToAbsoluteUri(Navigation.Uri).Query.Length > 1;
        if (hasQuery) ReadUrl();
        else _ = UpdateUrlAsync();
    }

    private void ReadUrl()
    {
        State.Filter = WatchUrl.ParseFilter(
            Category, Member, Song, Type, Source, Search,
            InFavorites ? Favorites.Ids : null, HideCompleted ? Watches.CompletedIds : null);
        State.RecentOldestFirst = RecentOldestFirst;
        State.AllOldestFirst = AllOldestFirst;
    }

    /// <summary>쇼츠 모두 보기에서 뒤로 가면 화면은 그대로고 주소만 바뀌므로 여기서 되돌린다.</summary>
    protected override void OnParametersSet()
    {
        var isHome = new Uri(Navigation.Uri).GetLeftPart(UriPartial.Path) == Navigation.BaseUri;
        if (!isHome || Navigation.Uri == _shownUrl) return;

        _shownUrl = Navigation.Uri;
        _urlChanges++;
        var before = State.Filter;
        ReadUrl();
        if (_catalog is null || State.Filter == before) return;
        Filter();
        ResetAllLimit();
        _scrollTo = ShortsOnly ? 0 : State.ScrollBeforeShorts;
    }

    private async Task UpdateUrlAsync()
    {
        var change = ++_urlChanges;
        await Task.Delay(UrlDelay);
        if (_disposed || change != _urlChanges) return;

        // 뒤로 가기를 누르면 조건을 하나씩 되돌리지 않고 바로 이전 화면으로 가게 한다.
        WriteUrl(replace: true);
    }

    private void WriteUrl(bool replace)
    {
        _urlChanges++;
        var url = State.ToUrl(Navigation);
        if (url == Navigation.Uri) return;
        _shownUrl = url;
        Navigation.NavigateTo(url, replace: replace);
    }

    /// <summary>다른 화면으로 옮긴 것처럼 보이므로 뒤로 가기로 돌아올 수 있게 한다.</summary>
    private void ShowAllShorts()
    {
        WriteUrl(replace: true);
        var js = (IJSInProcessRuntime)JS;
        State.ScrollBeforeShorts = js.GetValue<double>("scrollY");

        // 뒤로 갈 때 브라우저가 맞추는 위치가 우리가 되돌린 위치를 덮어쓴다.
        js.SetValue("history.scrollRestoration", "manual");

        var recentLimit = State.RecentLimit;
        Apply(State.Filter with { Type = VideoType.Short });
        State.RecentLimit = recentLimit;
        WriteUrl(replace: false);
        _scrollTo = 0;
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
        Hidden.Reload();
        _categories = [.. catalog.Videos.SelectMany(v => v.Categories).Distinct().Order()];
        _sources = [.. catalog.Videos.Select(v => v.Source).Distinct().Order()];
        _songs = [.. SongClassifier.All.Intersect(catalog.Videos.SelectMany(v => v.Songs))];
        _catalog = catalog;
        Filter();
        _listChanged = true;
    }

    private void Apply(VideoFilter filter)
    {
        State.Filter = filter;
        _ = UpdateUrlAsync();
        if (_catalog is null) return;

        Filter();
        State.RecentLimit = ListState.RecentPreviewCount;
        ResetAllLimit();
        _showFilters = true;
    }

    /// <summary>시청 완료 제외는 찾는 조건이 아니라 늘 켜 두는 설정에 가까워서 남긴다.</summary>
    private void ClearSearch() => Apply(new VideoFilter { CompletedIds = State.Filter.CompletedIds });

    private void ToggleFavoritesOnly() =>
        Apply(State.Filter with { FavoriteIds = FavoritesOnly ? null : Favorites.Ids });

    private void ToggleHideCompleted() =>
        Apply(State.Filter with { CompletedIds = HidesCompleted ? null : Watches.CompletedIds });

    private void OnFavoriteToggled(string videoId)
    {
        if (!FavoritesOnly) return;
        Filter();
        StateHasChanged();
    }

    private void OnHiddenToggled(string videoId)
    {
        Filter();
        _justHidden = Hidden.Ids.Contains(videoId) ? videoId : null;
        StateHasChanged();
        if (_justHidden is not null) _ = ClearJustHiddenAsync(videoId);
    }

    /// <summary>다른 기기의 기록이 들어오면 목록을 다시 만든다.</summary>
    private void Refresh()
    {
        if (_catalog is null) return;
        Filter();
        StateHasChanged();
    }

    /// <summary>되돌리기 안내를 잠시 보여준 뒤 지운다. 그 뒤에는 관리 화면에서 되돌린다.</summary>
    private async Task ClearJustHiddenAsync(string videoId)
    {
        await Task.Delay(TimeSpan.FromSeconds(8));
        if (_justHidden != videoId) return;
        _justHidden = null;
        StateHasChanged();
    }

    private void Filter()
    {
        var filter = State.Filter;
        _visible = [.. _catalog!.Videos.Where(v => !Hidden.Ids.Contains(v.Id))];
        var candidates = _visible.Where(filter.MatchesExceptCategory).ToList();
        _categoryTotal = candidates.Count;
        _categoryCounts = candidates.SelectMany(v => v.Categories).CountBy(c => c).ToDictionary();

        var now = DateTimeOffset.UtcNow;
        var matched = candidates.Where(filter.Matches).ToList();
        _all = filter.Type is null ? [.. matched.Where(v => v.Type != VideoType.Short)] : matched;
        _shorts = filter.Type is null ? [.. matched.Where(v => v.Type == VideoType.Short)] : [];
        _recent = [.. _all.Where(v => filter.Features(v) && KoreanTime.IsRecent(v.PublishedAt, now))];
        _today = KoreanTime.From(now);
        _onThisDay = OnThisDay.Select(_visible, now);
        _watching = ContinueWatching.Select(_visible, Watches.Get);
    }

    private IEnumerable<Video> Unwatched(Binge binge) => binge.Remaining(
        _visible, id => Watches.GetStatus(id) == WatchStatus.Completed, DateTimeOffset.UtcNow);

    private void StartBinge(Binge binge)
    {
        if (Unwatched(binge).FirstOrDefault() is not { } first) return;
        History.Start();
        Navigation.NavigateTo(WatchUrl.For(Navigation, first.Id, binge));
    }

    private void ChangeRecentSort(bool oldestFirst)
    {
        State.RecentOldestFirst = oldestFirst;
        _ = UpdateUrlAsync();
    }

    private void ChangeAllSort(bool oldestFirst)
    {
        State.AllOldestFirst = oldestFirst;
        _ = UpdateUrlAsync();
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

        if (_scrollTo is { } y)
        {
            _scrollTo = null;
            await JS.InvokeVoidAsync("scrollTo", 0, y);
        }

        if (_showFilters)
        {
            // 목록을 내린 채 조건을 바꾸면 결과 중간에 놓이므로 처음으로 올린다.
            _showFilters = false;
            _scrollModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/scroll.js");
            await _scrollModule.InvokeVoidAsync("backTo", _filters);
        }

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
        _disposed = true;
        _leaving?.Dispose();
        Favorites.Toggled -= OnFavoriteToggled;
        Hidden.Toggled -= OnHiddenToggled;
        Sync.Received -= Refresh;
        if (_scroll is not null)
        {
            await _scroll.InvokeVoidAsync("dispose");
            await _scroll.DisposeAsync();
        }
        if (_module is not null) await _module.DisposeAsync();
        if (_scrollModule is not null) await _scrollModule.DisposeAsync();
        _self?.Dispose();
    }
}
