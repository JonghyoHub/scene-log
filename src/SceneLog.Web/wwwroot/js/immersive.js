// 재생 화면을 전체 화면으로 띄우고, 위아래로 스크롤하면 이전이나 다음 영상으로 넘긴다.
// 플레이어 위를 덮지 않으려고 이전, 지금, 다음 영상을 세로로 늘어놓은 상자를 실제로 스크롤한다.
const settleDelay = 120;
const lockAfterChange = 500;
const wheelThreshold = 30;

export function enter(stage, component) {
    // 휠은 한 칸만 움직여도 넘기고, 손가락은 브라우저의 스크롤 맞춤에 맡긴다.
    const usesWheel = matchMedia('(pointer: fine)').matches;
    let settleTimer;
    let unlockTimer;
    let changing = false;
    let disposed = false;

    const center = () => stage.querySelector('.current').offsetTop;
    const offset = () => stage.scrollTop - center();

    function recenter() {
        changing = true;
        stage.style.overflowY = 'hidden';
        stage.scrollTo({ top: center(), behavior: 'instant' });
        clearTimeout(unlockTimer);
        // 남은 관성으로 여러 개가 한꺼번에 넘어가지 않게 잠깐 멈춘다.
        unlockTimer = setTimeout(() => {
            stage.style.overflowY = '';
            stage.scrollTo({ top: center(), behavior: 'instant' });
            changing = false;
        }, lockAfterChange);
    }

    function onScroll() {
        clearTimeout(settleTimer);
        if (!changing) settleTimer = setTimeout(settle, settleDelay);
    }

    function settle() {
        const moved = offset();
        if (Math.abs(moved) < 2) return;
        if (Math.abs(moved) >= stage.clientHeight * 0.9) {
            changing = true;
            component.invokeMethodAsync('OnSwipe', moved > 0);
        } else if (usesWheel) {
            const direction = Math.abs(moved) > wheelThreshold ? Math.sign(moved) : 0;
            stage.scrollTo({ top: center() + direction * stage.clientHeight, behavior: 'smooth' });
        }
    }

    function onKeyDown(e) {
        if (e.key === 'Escape') {
            component.invokeMethodAsync('OnImmersiveClosed');
        } else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            const direction = e.key === 'ArrowDown' ? 1 : -1;
            if (!changing) stage.scrollTo({ top: center() + direction * stage.clientHeight, behavior: 'smooth' });
        }
    }

    function onFullscreenChange() {
        if (document.fullscreenElement !== stage) component.invokeMethodAsync('OnImmersiveClosed');
    }

    stage.addEventListener('scroll', onScroll);
    document.addEventListener('keydown', onKeyDown);
    window.addEventListener('resize', recenter);
    recenter();

    // 아이폰은 영상이 아닌 요소의 전체 화면을 지원하지 않는다. 그때는 브라우저 창을 가득 채운다.
    stage.requestFullscreen?.()
        .then(() => {
            // 켜지는 사이에 닫았으면 되돌린다.
            if (disposed) document.exitFullscreen();
            else document.addEventListener('fullscreenchange', onFullscreenChange);
        })
        .catch(() => { });

    return {
        recenter,
        dispose() {
            disposed = true;
            clearTimeout(settleTimer);
            clearTimeout(unlockTimer);
            stage.style.overflowY = '';
            stage.removeEventListener('scroll', onScroll);
            document.removeEventListener('keydown', onKeyDown);
            document.removeEventListener('fullscreenchange', onFullscreenChange);
            window.removeEventListener('resize', recenter);
            if (document.fullscreenElement === stage) document.exitFullscreen();
        },
    };
}
