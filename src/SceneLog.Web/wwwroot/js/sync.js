// Firebase 로그인과 기록 저장을 SyncService에 이어준다. 동기화를 쓸 때만 불러온다.
const sdk = 'https://www.gstatic.com/firebasejs/13.5.1';
const batchLimit = 200;

export async function connect(config, component) {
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

    return {
        email: () => session.currentUser?.email ?? null,

        signIn: () => withCode(async () => {
            const provider = new auth.GoogleAuthProvider();
            provider.setCustomParameters({ prompt: 'select_account' });
            await auth.signInWithPopup(session, provider);
        }),

        signOut: () => withCode(() => auth.signOut(session)),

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
            while (true) {
                const { docs } = await store.getDocs(store.query(videos(), store.limit(batchLimit)));
                if (docs.length === 0) return;
                const batch = store.writeBatch(db);
                for (const doc of docs) batch.delete(doc.ref);
                await batch.commit();
            }
        }),
    };

    function parseCursor(cursor) {
        const [seconds, nanoseconds] = cursor.split(':').map(Number);
        return new store.Timestamp(seconds, nanoseconds);
    }
}

// .NET에는 오류 메시지만 전달되므로, 구분할 수 있게 오류 코드를 메시지로 넘긴다.
async function withCode(action) {
    try {
        return await action();
    } catch (error) {
        throw new Error(error.code ?? error.message);
    }
}
