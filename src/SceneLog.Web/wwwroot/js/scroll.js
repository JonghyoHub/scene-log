// 요소가 고정된 상단바 위로 다 지나갔을 때만 다시 보이게 올린다.
export function backTo(element) {
    const top = document.querySelector('.top').offsetHeight;
    const rect = element.getBoundingClientRect();
    if (rect.bottom < top) window.scrollBy(0, rect.top - top);
}
