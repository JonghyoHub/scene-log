// 앱이나 새 탭으로 첫 화면을 열 때 시작 화면을 보여준다. 첫 화면이 그려지기 전에 덮어야 해서 모듈이 아닌 일반 스크립트로 부른다.
(() => {
    const isReduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
    const introTime = isReduced ? 1500 : 3700;
    const exitTime = isReduced ? 0 : 900;
    const maxWait = 15000;
    // 영상 주소로 바로 열면 플레이어를 가리게 되므로 첫 화면에서만 쓴다. 조건이 담긴 주소는 결과를 바로 보여준다.
    const isHome = location.pathname === new URL(document.baseURI).pathname && !location.search;
    // 탭마다 따로 남는 값이라 새로고침할 때는 다시 나오지 않는다.
    if (!isHome || sessionStorage.getItem('scenelog.splash')) return;
    sessionStorage.setItem('scenelog.splash', '1');

    // 지난 활동의 로고. 가운데에 차례로 나온 뒤 활동 색을 입고 x, y로 물러나 width 크기로 남는다.
    // haze는 그때 퍼지는 향의 색이다.
    const eras = [
        { id: 'debut', size: 250, haze: '#b9b4cf', tint: '#d9d2ee', x: -104, y: -190, turn: -10, width: 122 },
        { id: 'glow-up', size: 244, haze: '#dcd6ea', tint: '#ffffff', x: 78, y: -208, turn: 7, width: 86 },
        { id: 'dearest', size: 232, haze: '#58b04a', tint: '#8ee07c', x: -20, y: -142, turn: 4, width: 108 },
        { id: 'lip-bomb', size: 246, haze: '#ff7fa8', tint: '#ff9dbb', x: 112, y: -138, turn: -9, width: 106 },
        { id: 'runaway', size: 250, haze: '#4f8f7c', tint: '#9fd8c4', x: -124, y: 64, turn: -8, width: 94 },
        { id: 'pretty-girl', size: 244, haze: '#fc6fcf', tint: '#ff9fe0', x: 122, y: 48, turn: 9, width: 98 },
    ];
    const firstLogo = 0.68;
    const interval = 0.37;
    const logoY = -34;
    const lastLogo = firstLogo + eras.length * interval;
    // 색은 로고보다 조금 먼저 바뀌기 시작한다.
    const hazeDelay = i => firstLogo + Math.max(0, i - 0.35) * interval;

    const logo = (id, style = '', name = '') => `<svg class="${name}" style="${style}"><use href="#logo-${id}" /></svg>`;

    const haze = (color, i, name) => `<canvas class="splash-haze ${name}" width="128" height="128" data-color="${color}" style="--delay: ${hazeDelay(i)}s"></canvas>`;

    const era = ({ id, size, tint, x, y, turn, width }, i) => `
        <div class="splash-era" style="top: ${logoY}px; --delay: ${firstLogo + i * interval}s; --rest: translate(${x}px, ${y - logoY}px) scale(${width / size}) rotate(${turn}deg)">
            <div class="splash-appear">
                <div class="splash-float" style="width: ${size}px; --sway: ${i % 2 ? -9 : 9}px; --time: ${2.6 + i * 0.23}s">
                    ${logo(id, '', 'splash-plain')}${logo(id, `color: ${tint}`, 'splash-tint')}
                </div>
            </div>
        </div>`;

    const drops = (delay, reach) => Array.from({ length: 8 }, (_, i) => {
        const angle = (52 + (i * 7 % 8) * 11) * Math.PI / 180;
        const distance = reach * (0.45 + (i * 5 % 8) * 0.075);
        return `<div class="splash-drop" style="--size: ${3 + i % 3 * 1.5}px; --delay: ${delay + i % 4 * 0.02}s; --to: translate(${Math.cos(angle) * distance}px, ${132 - Math.sin(angle) * distance}px)"></div>`;
    }).join('');

    // 앱 아이콘(favicon.svg)과 같은 로고. 가운데가 0이고 너비는 100이다.
    const mark = 'M-39 42.1C-38.3 38.4-37.6 34.7-36.9 31C-35.3 32-33.8 33.1-32.1 33.9C-30.4 34.7-28.6 35.3-26.7 35.4C-24.9 35.6-22.9 35.3-21.2 34.7C-19.5 34-17.9 32.9-16.7 31.4C-15.5 30-14.8 28.2-14.6 26.4C-14.4 24.6-14.7 22.6-15.4 20.9C-16.2 19.2-17.4 17.7-18.7 16.4C-20.1 15.1-21.6 13.9-23.1 12.9C-24.7 11.8-26.3 10.7-27.9 9.7C-29.5 8.7-31.1 7.6-32.6 6.5C-34.2 5.5-35.7 4.3-37.2 3.2C-38.7 2-40.1 0.7-41.4-0.6C-42.8-2-44-3.4-45.1-4.9C-46.2-6.5-47.2-8.1-48-9.8C-48.7-11.5-49.2-13.3-49.6-15.2C-49.9-17.1-50.1-19-50-20.9C-49.8-22.7-49.5-24.6-49-26.4C-48.4-28.2-47.7-30-46.8-31.6C-45.9-33.3-44.8-34.8-43.6-36.2C-42.3-37.7-40.9-38.9-39.3-40C-37.8-41.1-36.1-42-34.4-42.7C-32.6-43.4-30.8-43.9-28.9-44.2C-27.1-44.5-25.2-44.6-23.3-44.4C-21.4-44.2-19.5-43.9-17.7-43.5C-15.9-43-14.1-42.3-12.4-41.5C-10.7-40.6-9.2-39.5-7.9-38.1C-6.5-36.8-5.5-35.2-4.7-33.5C-3.9-31.8-3.4-30-3.1-28.1C-2.9-26.2-2.9-24.3-3.2-22.4C-3.5-20.6-3.9-18.7-4.5-16.9C-5.1-15.1-5.7-13.3-6.3-11.6C-7-9.8-7.8-8-8-6.2C-8.1-5.5-8.2-4.9-8.1-4.3C-8-3.7-7.7-3.1-7.2-2.8C-6.7-2.4-6-2.3-5.4-2.4C-4.8-2.5-4.2-2.8-3.7-3.1C-3.2-3.5-2.9-4-2.5-4.6C-2.2-5.1-2-5.7-1.7-6.3C-1.5-6.8-1.3-7.5-0.9-7.9C-0.5-8.3 0.2-8.4 0.7-8.1C1.2-7.7 1.4-7.1 1.6-6.5C1.9-5.9 2.1-5.3 2.4-4.8C2.8-4.3 3.1-3.8 3.6-3.3C4.1-2.9 4.6-2.5 5.1-2.2C5.7-1.9 6.2-1.6 6.8-1.4C7.4-1.2 8-1.1 8.6-0.9C9.2-0.7 9.8-0.5 10.4-0.2C11 0 11.6 0.2 12.1 0.6C12.7 0.9 13.2 1.2 13.6 1.7C14.9 3 15.4 5 15.4 6.8C15.4 8.7 14.8 10.5 14.3 12.3C13.7 14.1 13.1 15.9 12.5 17.7C11.9 19.5 11.4 21.3 11.2 23.2C11 25.1 11.1 27 11.7 28.7C12.3 30.5 13.4 32.1 14.8 33.3C16.2 34.6 17.8 35.5 19.6 36.1C21.4 36.7 23.3 37 25.2 37.1C27 37.1 28.9 36.9 30.7 36.3C32.5 35.7 34.2 34.8 35.6 33.6C37.1 32.4 38.3 30.9 39.2 29.3C40.1 27.7 40.8 25.9 41.2 24.1C41.6 22.2 41.7 20.3 41.6 18.4C41.4 16.6 40.9 14.7 40.1 13C39.4 11.3 38.4 9.7 37.2 8.2C36.1 6.7 34.8 5.3 33.4 4C32 2.7 30.6 1.4 29.1 0.3C27.5-0.8 26-1.9 24.4-2.9C22.8-4 21.1-4.9 19.6-6C18-7 16.4-8.1 14.9-9.3C13.5-10.5 12.1-11.8 10.8-13.2C9.6-14.7 8.5-16.2 7.7-17.9C6.9-19.6 6.3-21.4 6.1-23.3C5.8-25.2 5.9-27.1 6.3-28.9C6.7-30.8 7.5-32.5 8.5-34.1C9.6-35.6 10.9-37 12.5-38C14-39.1 15.7-40 17.5-40.6C19.2-41.3 21.1-41.7 23-41.9C24.9-42.2 26.8-42.2 28.6-42.2C30.6-42.3 32.5-42.2 34.4-42.2C35.9-42.2 37.4-42.2 39-42.1C38.3-38.4 37.6-34.7 36.9-31C35.3-32 33.8-33.1 32.1-33.9C30.4-34.7 28.6-35.3 26.7-35.4C24.9-35.6 22.9-35.3 21.2-34.7C19.5-34 17.9-32.9 16.7-31.4C15.5-30 14.8-28.2 14.6-26.4C14.4-24.6 14.7-22.6 15.4-20.9C16.2-19.2 17.4-17.7 18.7-16.4C20.1-15.1 21.6-13.9 23.1-12.9C24.7-11.8 26.3-10.7 27.9-9.7C29.5-8.7 31.1-7.6 32.6-6.5C34.2-5.5 35.7-4.3 37.2-3.2C38.7-2 40.1-0.7 41.4 0.6C42.8 2 44 3.4 45.1 4.9C46.2 6.5 47.2 8.1 48 9.8C48.7 11.5 49.2 13.3 49.6 15.2C49.9 17.1 50.1 19 50 20.9C49.8 22.7 49.5 24.6 49 26.4C48.4 28.2 47.7 30 46.8 31.6C45.9 33.3 44.8 34.8 43.6 36.2C42.3 37.7 40.9 38.9 39.3 40C37.8 41.1 36.1 42 34.4 42.7C32.6 43.4 30.8 43.9 28.9 44.2C27.1 44.5 25.2 44.6 23.3 44.4C21.4 44.2 19.5 43.9 17.7 43.5C15.9 43 14.1 42.3 12.4 41.5C10.7 40.6 9.2 39.5 7.9 38.1C6.5 36.8 5.5 35.2 4.7 33.5C3.9 31.8 3.4 30 3.1 28.1C2.9 26.2 2.9 24.3 3.2 22.4C3.5 20.6 3.9 18.7 4.5 16.9C5.1 15.1 5.7 13.3 6.3 11.6C7 9.8 7.8 8 8 6.2C8.1 5.5 8.2 4.9 8.1 4.3C8 3.7 7.7 3.1 7.2 2.8C6.7 2.4 6 2.3 5.4 2.4C4.8 2.5 4.2 2.8 3.7 3.1C3.2 3.5 2.9 4 2.5 4.6C2.2 5.1 2 5.7 1.7 6.3C1.5 6.8 1.3 7.5 0.9 7.9C0.5 8.3-0.2 8.4-0.7 8.1C-1.2 7.7-1.4 7.1-1.6 6.5C-1.9 5.9-2.1 5.3-2.4 4.8C-2.8 4.3-3.1 3.8-3.6 3.3C-4.1 2.9-4.6 2.5-5.1 2.2C-5.7 1.9-6.2 1.6-6.8 1.4C-7.4 1.2-8 1.1-8.6 0.9C-9.2 0.7-9.8 0.5-10.4 0.2C-11 0-11.6-0.2-12.1-0.6C-12.7-0.9-13.2-1.2-13.6-1.7C-14.9-3-15.4-5-15.4-6.8C-15.4-8.7-14.8-10.5-14.3-12.3C-13.7-14.1-13.1-15.9-12.5-17.7C-11.9-19.5-11.4-21.3-11.2-23.2C-11-25.1-11.1-27-11.7-28.7C-12.3-30.5-13.4-32.1-14.8-33.3C-16.2-34.6-17.8-35.5-19.6-36.1C-21.4-36.7-23.3-37-25.2-37.1C-27-37.1-28.9-36.9-30.7-36.3C-32.5-35.7-34.2-34.8-35.6-33.6C-37.1-32.4-38.3-30.9-39.2-29.3C-40.1-27.7-40.8-25.9-41.2-24.1C-41.6-22.2-41.7-20.3-41.6-18.4C-41.4-16.6-40.9-14.7-40.1-13C-39.4-11.3-38.4-9.7-37.2-8.2C-36.1-6.7-34.8-5.3-33.4-4C-32-2.7-30.6-1.4-29.1-0.3C-27.5 0.8-26 1.9-24.4 2.9C-22.8 4-21.1 4.9-19.6 6C-18 7-16.4 8.1-14.9 9.3C-13.5 10.5-12.1 11.8-10.8 13.2C-9.6 14.7-8.5 16.2-7.7 17.9C-6.9 19.6-6.3 21.4-6.1 23.3C-5.8 25.2-5.9 27.1-6.3 28.9C-6.7 30.8-7.5 32.5-8.5 34.1C-9.6 35.6-10.9 37-12.5 38C-14 39.1-15.7 40-17.5 40.6C-19.2 41.3-21.1 41.7-23 41.9C-24.9 42.2-26.8 42.2-28.6 42.2C-30.6 42.3-32.5 42.2-34.4 42.2C-35.9 42.2-37.4 42.2-39 42.1z';
    const label = (name, fill) => `<svg class="${name}" viewBox="0 0 96 96"><path transform="translate(48 48) scale(.634)" d="${mark}" fill="${fill}" /></svg>`;

    const liquid = 'M8 50q20-9 40 0t40 0v22q0 16-16 16H24Q8 88 8 72z';
    const splash = document.createElement('div');
    splash.id = 'splash';
    splash.ariaHidden = 'true';
    splash.style.setProperty('--interval', `${interval}s`);
    splash.innerHTML = `
        <div class="splash-back"></div>
        <div class="splash-stage">
            <div class="splash-air">
                <div class="splash-burst" style="--delay: ${firstLogo}s">${haze(eras[0].haze, 0, 'first')}</div>
                ${eras.slice(1).map((e, i) => haze(e.haze, i + 1, '')).join('')}${haze('#8da8b1', eras.length, 'last')}
                ${drops(0.64, 150)}${drops(0.92, 165)}
                <div class="splash-eras">${eras.map(era).join('')}</div>
            </div>
            <div class="splash-logo" style="--delay: ${lastLogo}s">${logo('pulse')}</div>
            <p class="splash-name" style="--delay: ${lastLogo + 0.3}s">SceneLog</p>
            <div class="splash-flask">
                <div class="splash-bottle">
                    <div class="splash-press"><div class="splash-cap"></div></div>
                    <div class="splash-neck"></div>
                    <svg class="splash-body" viewBox="0 0 96 96"><rect width="96" height="96" rx="24" fill="#8da8b1" /></svg>
                    <svg class="splash-glass" viewBox="0 0 96 96">
                        <path d="${liquid}" fill="#5f8290" opacity=".5" />
                        ${eras.map((e, i) => `<path class="splash-liquid" style="--delay: ${firstLogo + (i - 0.35) * interval}s" d="${liquid}" fill="${e.haze}" />`).join('')}
                        <path d="M8 50q20-9 40 0t40 0" stroke="#dfe9ee" stroke-width="1.5" fill="none" opacity=".7" />
                        <rect x="7" y="7" width="82" height="82" rx="18" fill="none" stroke="#fff" stroke-width="1.5" opacity=".35" />
                        <path d="M15 66V28q0-13 12-13" stroke="#fff" stroke-width="4" stroke-linecap="round" fill="none" opacity=".6" />
                    </svg>
                    <svg class="splash-tile" viewBox="0 0 96 96">
                        <defs>
                            <linearGradient id="splash-tile" x2="1" y2="1"><stop stop-color="#2f3e46" /><stop offset="1" stop-color="#192125" /></linearGradient>
                            <linearGradient id="splash-mark" gradientUnits="userSpaceOnUse" x1="-50" y1="-30" x2="50" y2="30"><stop stop-color="#cfc6f0" /><stop offset=".35" stop-color="#ffd3e2" /><stop offset=".65" stop-color="#ff9dbb" /><stop offset="1" stop-color="#ff9fe0" /></linearGradient>
                        </defs>
                        <rect width="96" height="96" rx="24" fill="url(#splash-tile)" />
                    </svg>
                    ${label('splash-label', '#fff')}${label('splash-mark', 'url(#splash-mark)')}
                </div>
            </div>
        </div>
        <div class="splash-bar"></div>`;
    // 자리는 너비 375를 기준으로 잡았으므로 더 좁거나 낮은 화면에서는 전체를 줄인다.
    const scale = Math.min(1, innerWidth / 375, innerHeight / 620);
    splash.querySelector('.splash-stage').style.transform = `scale(${scale})`;
    // 향은 화면보다 커서 CSS 그라데이션으로 그리면 움직임이 끊긴다. 작게 한 번 그려서 늘려 쓴다.
    for (const canvas of splash.querySelectorAll('canvas')) {
        const context = canvas.getContext('2d');
        const gradient = context.createRadialGradient(64, 64, 0, 64, 64, 64);
        [[0, 'ff'], [0.45, '73'], [0.76, '1c'], [1, '00']].forEach(([stop, alpha]) => gradient.addColorStop(stop, canvas.dataset.color + alpha));
        context.fillStyle = gradient;
        context.fillRect(0, 0, 128, 128);
    }
    document.body.prepend(splash);

    const openedAt = performance.now();
    let startedAt = null;
    // 로고를 받을 때까지는 안드로이드가 보여준 아이콘 모습 그대로 기다린다.
    fetch('images/splash-logos.svg')
        .then(response => response.ok ? response.text() : Promise.reject(new Error(`로고 응답 ${response.status}`)))
        .then(svg => {
            splash.insertAdjacentHTML('afterbegin', svg);
            // 아이콘이 한 번 그려진 뒤에 시작해야 병으로 바뀌는 앞부분이 건너뛰어지지 않는다.
            requestAnimationFrame(() => requestAnimationFrame(() => {
                splash.classList.add('playing');
                startedAt = performance.now();
            }));
        })
        // 로고를 못 받으면 아이콘만 보여주다 목록이 준비되는 대로 걷어낸다.
        .catch(() => startedAt = -introTime);

    // 두 이름이 첫 화면의 로고와 제목 자리로 옮겨 가게 한다. 자리가 없으면 제자리에서 사라진다.
    const aim = (element, box) => {
        if (!box?.width) return element.classList.add('fading');
        const from = element.getBoundingClientRect();
        const current = getComputedStyle(element).transform.replace('none', '');
        element.style.setProperty('--to', `translate(${(box.x - from.x) / scale}px, ${(box.y - from.y) / scale}px) ${current} scale(${box.width / from.width})`);
    };
    const leave = () => {
        const banner = document.querySelector('#app .banner .logo')?.getBoundingClientRect();
        // 첫 화면의 로고 이미지(576x212)에는 여백이 있어서 글자 부분만 맞춘다.
        aim(splash.querySelector('.splash-logo'), banner && {
            x: banner.x + banner.width * 10 / 576,
            y: banner.y + banner.height * 11 / 212,
            width: banner.width * 556 / 576,
        });
        aim(splash.querySelector('.splash-name'), document.querySelector('#app .top h1')?.getBoundingClientRect());
        splash.classList.add('leaving');
        setTimeout(() => splash.remove(), exitTime);
    };

    const timer = setInterval(() => {
        const now = performance.now();
        const isOverdue = now - openedAt >= maxWait;
        const isPlayed = startedAt !== null && now - startedAt >= introTime;
        // 목록이나 오류 안내가 나왔으면 준비된 것이다. 너무 오래 걸리면 걷어서 원래 화면을 보여준다.
        const isReady = document.querySelector('#app .filters, #app .notice button');
        if (!isOverdue && !(isPlayed && isReady)) return;
        clearInterval(timer);
        leave();
    }, 50);

    // 누르면 기다리지 않고 건너뛴다.
    splash.addEventListener('click', () => {
        clearInterval(timer);
        splash.classList.add('skipped');
        setTimeout(() => splash.remove(), isReduced ? 0 : 250);
    }, { once: true });
})();
