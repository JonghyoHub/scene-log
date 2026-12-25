// 유튜브 플레이어를 만들고 재생 위치를 YouTubePlayer 컴포넌트에 알려준다.
const reportInterval = 5000;
const checkInterval = 250;
let api;

function loadApi() {
    return api ??= new Promise((resolve, reject) => {
        window.onYouTubeIframeAPIReady = () => resolve(window.YT);
        const script = document.createElement('script');
        script.src = 'https://www.youtube.com/iframe_api';
        script.onerror = () => {
            api = undefined;
            script.remove();
            reject(new Error('유튜브 플레이어를 불러오지 못했습니다.'));
        };
        document.head.append(script);
    });
}

export async function create(container, component, videoId, startSeconds, loop) {
    const YT = await loadApi();
    let playing = false;
    let ready = false;
    let pending = null;
    let lastPosition = 0;
    let lastReportedAt = 0;

    // 플레이어가 대상 요소를 iframe으로 바꾸므로 Blazor가 관리하지 않는 요소를 넘긴다.
    const target = document.createElement('div');
    container.append(target);

    const player = new YT.Player(target, {
        width: '100%',
        height: '100%',
        videoId,
        playerVars: { autoplay: 1, playsinline: 1, rel: 0, start: Math.floor(startSeconds) },
        events: {
            onReady: () => {
                ready = true;
                loadPending();
            },
            onStateChange: ({ data }) => {
                const wasPlaying = playing;
                playing = data === YT.PlayerState.PLAYING;
                if (data === YT.PlayerState.ENDED) {
                    lastPosition = 0;
                    if (loop) restart();
                    report(true);
                } else if (playing || (wasPlaying && data === YT.PlayerState.PAUSED)) {
                    report();
                }
            },
            onError: () => component.invokeMethod('OnPlayerError'),
        },
    });

    // 페이지가 닫히기 전에 저장이 끝나도록 동기로 부른다.
    function report(ended = false) {
        lastReportedAt = Date.now();
        component.invokeMethod('OnPlayerProgress', videoId, player.getCurrentTime() || 0, player.getDuration() || 0, ended);
    }

    function reportIfPlaying() {
        if (playing) report();
    }

    function loadPending() {
        if (pending) player.loadVideoById(pending);
        pending = null;
    }

    function restart() {
        player.seekTo(0, true);
        player.playVideo();
    }

    // 쇼츠는 끝나면 종료 신호 없이 처음부터 반복되기도 한다. 끝에서 처음으로 돌아간 것을 직접 알아챈다.
    function check() {
        if (!playing) return;
        const position = player.getCurrentTime() || 0;
        const duration = player.getDuration() || 0;
        const looped = duration > 0 && lastPosition > duration - 1 && position < Math.min(1, duration / 2);
        lastPosition = position;
        if (looped) {
            // 알린 뒤에는 바로 다음 영상으로 바뀔 수 있으므로 먼저 멈춘다.
            if (!loop) player.pauseVideo();
            report(true);
        } else if (Date.now() - lastReportedAt >= reportInterval) {
            report();
        }
    }

    const timer = setInterval(check, checkInterval);
    window.addEventListener('pagehide', reportIfPlaying);

    return {
        restart() {
            if (ready) restart();
        },
        load(nextVideoId, startSeconds) {
            reportIfPlaying();
            playing = false;
            lastPosition = 0;
            videoId = nextVideoId;
            // 준비되기 전에 바뀌면 onReady에서 불러온다.
            pending = { videoId, startSeconds: Math.floor(startSeconds) };
            if (ready) loadPending();
        },
        setLoop(value) {
            loop = value;
        },
        dispose() {
            reportIfPlaying();
            playing = false;
            clearInterval(timer);
            window.removeEventListener('pagehide', reportIfPlaying);
            player.destroy();
        },
    };
}
