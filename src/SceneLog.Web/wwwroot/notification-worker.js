// 앱이 닫혀 있어도 새 영상 알림을 받는 서비스 워커. 파일을 저장해 두지 않으므로 배포한 화면은 늘 바로 반영된다.
self.addEventListener('install', () => self.skipWaiting());

self.addEventListener('push', event => {
    const { title, body, url } = event.data?.json().data ?? {};
    if (!title) return;
    event.waitUntil(self.registration.showNotification(title, {
        body,
        icon: 'images/icon-192.png',
        badge: 'images/badge-96.png',
        // 같은 영상의 알림이 두 번 와도 하나만 남긴다.
        tag: url || title,
        data: { url },
    }));
});

self.addEventListener('notificationclick', event => {
    event.notification.close();
    event.waitUntil(clients.openWindow(new URL(event.notification.data.url, self.registration.scope)));
});
