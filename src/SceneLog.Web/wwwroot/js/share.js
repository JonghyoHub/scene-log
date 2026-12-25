// 폰과 태블릿은 공유 메뉴를 열고, 그 밖에는 링크를 복사한다. 화면에 보여줄 결과를 돌려준다.
export async function share(title, url) {
    try {
        if (navigator.share && matchMedia('(pointer: coarse)').matches) {
            await navigator.share({ title, url });
            return 'shared';
        }
        await navigator.clipboard.writeText(url);
        return 'copied';
    } catch (e) {
        return e.name === 'AbortError' ? 'shared' : 'failed';
    }
}
