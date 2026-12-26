// Firebase 로그인과 기록 저장을 SyncService에 이어준다. 동기화를 쓸 때만 불러온다.
const sdk = 'https://www.gstatic.com/firebasejs/13.5.1';
const batchLimit = 200;
const deviceKey = 'scenelog.notification.device';

export async function connect({ vapidKey, ...config }, component) {
    const [{ initializeApp }, auth, store] = await Promise.all([
        import(`${sdk}/firebase-app.js`),
        import(`${sdk}/firebase-auth.js`),
        import(`${sdk}/firebase-firestore-lite.js`),
    ]);
    const app = initializeApp({ ...config, authDomain: `${config.projectId}.firebaseapp.com` });
    const session = auth.getAuth(app);
    const db = store.getFirestore(app);
    await session.authStateReady();

    document.addEventListener('visibilitychange', () =>
        component.invokeMethodAsync('OnPageVisibilityChanged', document.visibilityState === 'hidden'));
    window.addEventListener('online', () => component.invokeMethodAsync('OnPageVisibilityChanged', false));

    // 다른 탭에서 로그아웃했을 수도 있어 부를 때마다 확인한다.
    function videos() {
        if (!session.currentUser) throw new Error('signed-out');
        return store.collection(db, 'users', session.currentUser.uid, 'videos');
    }

    // 알림을 켠 기기는 사용자 아래에 하나씩 적어 두고, 수집기가 이 목록으로 알림을 보낸다.
    function devices() {
        return store.collection(db, 'users', session.currentUser.uid, 'devices');
    }

    async function messaging() {
        const module = await import(`${sdk}/firebase-messaging.js`);
        if (!('PushManager' in window) || !await module.isSupported()) throw new Error('notification-unsupported');
        return { ...module, instance: module.getMessaging(app) };
    }

    async function registerDevice() {
        if (!session.currentUser) throw new Error('signed-out');
        const { getToken, instance } = await within('load', messaging());
        await within('worker', navigator.serviceWorker.register(new URL('notification-worker.js', document.baseURI)));
        const serviceWorkerRegistration = await within('worker', navigator.serviceWorker.ready);
        const token = await within('token', getToken(instance, { vapidKey, serviceWorkerRegistration }));
        const id = localStorage.getItem(deviceKey) ?? crypto.randomUUID();
        await within('save', store.setDoc(store.doc(devices(), id), { token, updatedAt: store.serverTimestamp() }));
        localStorage.setItem(deviceKey, id);
    }

    async function forgetDevice() {
        const id = localStorage.getItem(deviceKey);
        if (!id) return;
        localStorage.removeItem(deviceKey);
        // 서버에서 지우지 못해도 토큰을 없애면 더는 오지 않고, 다음 발송 때 서버에서도 지워진다.
        const results = await Promise.allSettled([
            session.currentUser ? store.deleteDoc(store.doc(devices(), id)) : null,
            messaging().then(({ deleteToken, instance }) => deleteToken(instance)),
        ]);
        if (results.every(result => result.status === 'rejected')) {
            localStorage.setItem(deviceKey, id);
            throw results[0].reason;
        }
    }

    return {
        // 권한 창은 버튼을 누른 직후에만 열 수 있으므로 다른 일보다 먼저 묻는다.
        startNotifying: () => withCode(async () => {
            if (!('Notification' in window)) throw new Error('notification-unsupported');
            const permission = await within('permission', Notification.requestPermission());
            if (permission !== 'granted') throw new Error('notification-denied');
            await registerDevice();
        }),

        stopNotifying: () => withCode(() => within('stop', forgetDevice())),

        // 브라우저가 토큰을 바꿀 수 있어 앱을 열 때마다 다시 적는다. 권한을 거뒀으면 끈 것으로 본다.
        refreshNotifying: () => withCode(async () => {
            await (Notification.permission === 'granted' ? registerDevice() : forgetDevice());
        }),

        email: () => session.currentUser?.email ?? null,

        signIn: () => withCode(async () => {
            const provider = new auth.GoogleAuthProvider();
            provider.setCustomParameters({ prompt: 'select_account' });
            await auth.signInWithPopup(session, provider);
        }),

        signOut: () => withCode(async () => {
            await forgetDevice().catch(() => { });
            await auth.signOut(session);
        }),

        pull: cursor => withCode(async () => {
            const order = store.orderBy('syncedAt');
            const { docs } = await store.getDocs(cursor
                ? store.query(videos(), store.where('syncedAt', '>', parseCursor(cursor)), order)
                : store.query(videos(), order));
            const page = { cursor: null, videos: {} };
            for (const doc of docs) {
                const { syncedAt, ...entry } = doc.data();
                page.videos[doc.id] = entry;
                page.cursor = `${syncedAt.seconds}:${syncedAt.nanoseconds}`;
            }
            return JSON.stringify(page);
        }),

        push: json => withCode(async () => {
            const entries = Object.entries(JSON.parse(json).videos);
            for (let start = 0; start < entries.length; start += batchLimit) {
                const batch = store.writeBatch(db);
                for (const [id, entry] of entries.slice(start, start + batchLimit)) {
                    const data = { ...entry, syncedAt: store.serverTimestamp() };
                    // 항목 단위로 통째로 바꾼다. 여기 없는 항목은 서버에 있는 대로 둔다.
                    batch.set(store.doc(videos(), id), data, { mergeFields: Object.keys(data) });
                }
                await batch.commit();
            }
        }),

        removeAll: () => withCode(async () => {
            for (const records of [videos(), devices()]) {
                while (true) {
                    const { docs } = await store.getDocs(store.query(records, store.limit(batchLimit)));
                    if (docs.length === 0) break;
                    const batch = store.writeBatch(db);
                    for (const doc of docs) batch.delete(doc.ref);
                    await batch.commit();
                }
            }
        }),
    };

    function parseCursor(cursor) {
        const [seconds, nanoseconds] = cursor.split(':').map(Number);
        return new store.Timestamp(seconds, nanoseconds);
    }
}

// 휴대폰에서는 권한 창이나 푸시 등록이 답을 주지 않기도 한다. 끝없이 기다리지 않고 멈춘 단계를 알린다.
function within(step, promise) {
    return Promise.race([
        promise,
        new Promise((_, reject) => setTimeout(() => reject(new Error(`notification-timeout-${step}`)), 30000)),
    ]);
}

// .NET에는 오류 메시지만 전달되므로, 구분할 수 있게 오류 코드를 메시지로 넘긴다.
async function withCode(action) {
    try {
        return await action();
    } catch (error) {
        throw new Error(error.code ?? error.message);
    }
}
