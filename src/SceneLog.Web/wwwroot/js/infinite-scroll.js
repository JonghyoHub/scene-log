// 목록 끝이 화면에 가까워지면 LoadMore를 부른다.
export function observe(sentinel, component) {
    const observer = new IntersectionObserver(async entries => {
        if (!entries.at(-1).isIntersecting) return;
        if (await component.invokeMethodAsync('LoadMore')) refresh();
    }, { rootMargin: '1000px' });

    // 끝 지점이 계속 화면 안에 있으면 다시 알려주지 않으므로 새로 관찰한다.
    function refresh() {
        observer.unobserve(sentinel);
        observer.observe(sentinel);
    }

    observer.observe(sentinel);
    return { refresh, dispose: () => observer.disconnect() };
}
