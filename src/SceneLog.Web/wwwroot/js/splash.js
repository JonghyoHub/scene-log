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
                    <svg viewBox="0 0 96 96"><rect width="96" height="96" rx="24" fill="#8da8b1" /></svg>
                    <svg class="splash-glass" viewBox="0 0 96 96">
                        <path d="${liquid}" fill="#5f8290" opacity=".5" />
                        ${eras.map((e, i) => `<path class="splash-liquid" style="--delay: ${firstLogo + (i - 0.35) * interval}s" d="${liquid}" fill="${e.haze}" />`).join('')}
                        <path d="M8 50q20-9 40 0t40 0" stroke="#dfe9ee" stroke-width="1.5" fill="none" opacity=".7" />
                        <rect x="7" y="7" width="82" height="82" rx="18" fill="none" stroke="#fff" stroke-width="1.5" opacity=".35" />
                        <path d="M15 66V28q0-13 12-13" stroke="#fff" stroke-width="4" stroke-linecap="round" fill="none" opacity=".6" />
                    </svg>
                    <svg viewBox="0 0 96 96"><path d="M36 28.5v39L69 48z" fill="#fff" /></svg>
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
