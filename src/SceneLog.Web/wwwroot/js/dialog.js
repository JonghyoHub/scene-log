export function open(dialog) {
    // 안쪽은 form이 모두 덮으므로 dialog를 직접 누른 것은 바깥을 누른 것이다.
    dialog.onclick = e => {
        if (e.target === dialog) dialog.close();
    };
    if (!dialog.open) dialog.showModal();
}

export function close(dialog) {
    dialog.close();
}
