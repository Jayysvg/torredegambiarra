"use strict";

const byId = (id) => document.getElementById(id);
const menu = byId("menu");
const game = byId("game");
const board = byId("board");
const canvas = board.getContext("2d");
const nextCanvas = byId("next").getContext("2d");
const reserveCanvas = byId("reserve-piece").getContext("2d");
const stability = byId("stability");
const stabilityFill = byId("stability-fill");
const stabilityLabel = byId("stability-label");
const achievement = byId("achievement");
const recordView = byId("record-view");
const scene = new Image();
scene.src = gameAssets.background;
const skyArt = new Image();
skyArt.src = gameAssets.sky;
const spaceArt = new Image();
spaceArt.src = gameAssets.space;
byId("menu-art").src = gameAssets.cover;
const sheets = Object.fromEntries(Object.entries(gameAssets.textures).map(([name, source]) => {
    const texture = new Image();
    texture.src = source;
    return [name, texture];
}));
const { pieces, crops } = gameAssets;
let tower = createTower(Matter, pieces, Math.random, impact);
let seed;
let achievementUntil = 0;
let shift = 0;
let cameraLock = null;
let aim = 0;
let rotated = false;
let active = false;
let pointer = null;
let accumulated = 0;
let previousFrame = performance.now();
let displayKey = "";
let soundEnabled = true;
let audioContext;
let impactGain;
const musicBuffers = new Map();
let currentTrack;
let lastImpact = -Infinity;
const clips = new Map();
const sparks = [];
const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
const keys = new Set();
const pointsFormat = new Intl.NumberFormat("pt-BR");
const metres = new Intl.NumberFormat("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

function formatted(score) {
    return metres.format(score / 100) + " m";
}

function begin(repeat = false) {
    menu.hidden = true;
    game.hidden = false;
    if (!repeat || seed === undefined)
        seed = crypto.getRandomValues(new Uint32Array(1))[0];
    tower = createTower(Matter, pieces, sequenceRandom(seed), impact);
    shift = 0;
    cameraLock = null;
    aim = 0;
    rotated = false;
    active = true;
    unlockSound();
    pointer = null;
    accumulated = 0;
    achievementUntil = 0;
    sparks.length = 0;
    byId("banner").hidden = true;
    refresh();
    byId("drop").focus({ preventScroll: true });
}

function showMenu() {
    active = false;
    pointer = null;
    keys.clear();
    game.hidden = true;
    byId("banner").hidden = true;
    menu.hidden = false;
    byId("start").focus({ preventScroll: true });
    syncMusic();
}

function ready() {
    return active && !tower.state.dropping && !tower.state.ended;
}

function rotate() {
    if (ready() && !pieces[tower.state.current].round) rotated = !rotated;
}

function reserve() {
    if (!ready() || pointer !== null || !tower.useReserve()) return;
    rotated = false;
    refresh();
}

function unlockSound() {
    if (!soundEnabled || !window.AudioContext) return;
    if (!audioContext) {
        audioContext = new AudioContext();
        impactGain = audioContext.createGain();
        impactGain.connect(audioContext.destination);
        for (const [name, clip] of Object.entries(gameAssets.audio)) {
            decodeSound(clip)
                .then(buffer => clips.set(name, buffer))
                .catch(() => {});
        }
        for (const [name, track] of Object.entries(gameAssets.music)) {
            decodeSound(track).then(buffer => {
                musicBuffers.set(name, buffer);
                syncMusic();
            }).catch(() => {});
        }
    }
    if (audioContext.state === "suspended")
        audioContext.resume().then(() => { updateSoundButtons(); syncMusic(); }).catch(() => {});
    updateSoundButtons();
    syncMusic();
}

function decodeSound(base64) {
    const bytes = Uint8Array.from(atob(base64), byte => byte.charCodeAt(0));
    return audioContext.decodeAudioData(bytes.buffer);
}

function updateSoundButtons() {
    const playing = soundEnabled && audioContext?.state === "running";
    byId("menu-sound").setAttribute("aria-pressed", String(playing));
    byId("menu-sound").textContent = playing ? "Silenciar" : "Ativar som";
    byId("sound").setAttribute("aria-pressed", String(soundEnabled));
    byId("sound").textContent = soundEnabled ? "Som" : "Sem som";
}

function toggleSound(fromMenu = false) {
    soundEnabled = fromMenu && audioContext?.state !== "running" ? true : !soundEnabled;
    if (impactGain) impactGain.gain.value = soundEnabled ? 1 : 0;
    unlockSound();
    updateSoundButtons();
    syncMusic();
}

function syncMusic() {
    if (!audioContext) return;
    const now = audioContext.currentTime;
    const scene = !menu.hidden ? "menu" : active ? "partida" : null;
    const buffer = soundEnabled && audioContext.state === "running" ? musicBuffers.get(scene) : null;
    if (currentTrack && currentTrack.source.buffer === buffer) return;
    if (currentTrack) {
        const { level, source } = currentTrack;
        level.gain.cancelAndHoldAtTime(now);
        level.gain.linearRampToValueAtTime(0, now + 0.2);
        source.stop(now + 0.22);
        currentTrack = null;
    }
    if (!buffer) return;

    const source = audioContext.createBufferSource();
    const level = audioContext.createGain();
    source.buffer = buffer;
    source.loop = true;
    level.gain.setValueAtTime(0, now);
    level.gain.linearRampToValueAtTime(scene === "menu" ? 0.32 : 0.38, now + 0.25);
    source.connect(level).connect(audioContext.destination);
    source.start();
    currentTrack = { source, level };
}

function impact(material, force, contact) {
    if (contact && !reducedMotion.matches && force > 1.35) {
        const color = material === "metal" ? "#fff0b4" : material === "madeira" ? "#ffb87e" : "#ecb7a4";
        for (let i = 0; i < Math.min(9, Math.floor(force + 3)) && sparks.length < 42; i++) {
            const energy = Math.min(0.32, force * 0.055);
            sparks.push({ x: contact.x, y: contact.y, dx: (Math.random() - 0.5) * energy,
                dy: -Math.random() * energy, life: 240 + Math.random() * 110, color });
        }
    }
    const clip = clips.get(material);
    if (!soundEnabled || !clip || audioContext.state !== "running" || audioContext.currentTime - lastImpact < 0.08)
        return;
    lastImpact = audioContext.currentTime;
    playClip(clip, Math.min(0.72, force * 0.15));
}

function playClip(clip, volume) {
    if (!soundEnabled || !clip || audioContext.state !== "running") return;
    const sound = audioContext.createBufferSource();
    const level = audioContext.createGain();
    sound.buffer = clip;
    level.gain.value = volume;
    sound.connect(level).connect(impactGain);
    sound.start();
}

function cameraBase() {
    cameraLock = 0;
    shift = 0;
    refresh();
}

function cameraTop() {
    cameraLock = null;
    refresh();
}

function panCamera(delta) {
    cameraLock = Math.max(0, Math.min(tower.height(), (cameraLock ?? shift) + delta));
    refresh();
}

function guidedDrop() {
    if (cameraLock === null) return tower.guideAt(aim, rotated);
    const { floor, scale } = geometry();
    return tower.guideAt(aim, rotated, { low: shift + tower.clearance * tower.unit, high: shift + (floor - 28) / scale });
}

function release() {
    if (!ready()) return;
    const placement = guidedDrop();
    if (!placement) return;
    tower.drop(placement.x, rotated, placement.y);
    achievementUntil = 0;
    pointer = null;
    refresh();
}

function finish() {
    active = false;
    syncMusic();
    byId("title").textContent = tower.state.won ? "Torre salva!" : "Fim de partida";
    const {bestScore, scoringHeight, scoringPieces} = tower.state;
    byId("detail").textContent = pointsFormat.format(bestScore) + " pts · " + formatted(scoringHeight)
        + " · " + scoringPieces + (scoringPieces === 1 ? " peça" : " peças");
    byId("play").textContent = "Repetir sequência";
    byId("new-sequence").hidden = false;
    recordView.hidden = false;
    drawRecord();
    byId("banner").hidden = false;
    byId("play").focus({ preventScroll: true });
}

function drawRecord() {
    const context = recordView.getContext("2d");
    const { width, height } = recordView;
    const state = tower.state;
    context.clearRect(0, 0, width, height);
    drawScenery(context, width, height);
    const floor = height - 27;
    const unit = tower.unit;
    const base = pieces[5];
    const span = state.record.reduce((width, pose) => Math.max(width, Math.abs(pose.x)
        + Math.max(pieces[pose.index].width, pieces[pose.index].height) * unit / 2), base.width * unit / 2);
    const scale = Math.min(0.85, (floor - 29) / (Math.max(1, state.scoringHeight / 100) * unit), (width / 2 - 12) / span);
    sprite(context, 5, width / 2, floor + base.height * unit * scale / 2, base.width * unit * scale, base.height * unit * scale);
    if (state.scoringHeight > 0) {
        const line = floor - state.scoringHeight / 100 * unit * scale;
        context.fillStyle = "#78322a";
        context.fillRect(9, line, width - 18, 1);
    }
    for (const pose of state.record) {
        const piece = pieces[pose.index];
        sprite(context, pose.index, width / 2 + pose.x * scale, floor + pose.y * scale,
            piece.width * unit * scale, piece.height * unit * scale, pose.angle);
    }
}

function supportHint(placement) {
    if (!placement || placement.contact === null) return { status: "Sem apoio", tone: "risk", percent: "" };
    const percent = Math.round(placement.coverage * 100) + "% · ";
    if (!placement.balanced) return { status: "Risco de tombar", tone: "risk", percent };
    if (placement.coverage >= 0.55) return { status: "Bom apoio", tone: "good", percent };
    return { status: "Apoio parcial", tone: "partial", percent };
}

function refresh() {
    const state = tower.state;
    const steady = state.calm > 0;
    const contract = tower.challenge();
    const placement = ready() ? guidedDrop() : null;
    const roomToDrop = !ready() || placement !== null;
    const hint = supportHint(placement);
    const key = [state.best, state.bestScore, state.scoringHeight, state.scoringPieces, state.lives, state.current, state.next, state.reserved, state.reservesLeft, state.dropping,
        steady, active, contract, roomToDrop, hint.percent, hint.tone, rotated, state.cushioned,
        cameraLock === null, cameraLock === 0].join("/");
    stabilityFill.style.transform = "scaleX(" + (state.dropping ? state.calm / tower.stillFrames : 0) + ")";
    if (key === displayKey) return;

    displayKey = key;
    byId("points").textContent = pointsFormat.format(state.bestScore);
    byId("best").textContent = formatted(state.scoringHeight);
    byId("scoring-pieces").textContent = state.scoringPieces;
    byId("lives").textContent = state.lives + " / " + tower.startingLives;
    byId("next-name").textContent = pieces[state.next].name;
    byId("reserve-name").textContent = state.reserved < 0 ? "Vazia" : pieces[state.reserved].name;
    byId("reserve").textContent = (state.reserved < 0 ? "Guardar" : "Trocar") + " · " + state.reservesLeft;
    byId("reserve").disabled = !ready() || state.reservesLeft === 0;
    byId("rotate").disabled = !ready() || Boolean(pieces[state.current].round);
    byId("drop").disabled = !ready() || !roomToDrop;
    byId("save-tower").hidden = !ready() || state.best < tower.milestone;
    const part = pieces[state.current];
    byId("status").dataset.tone = ready() ? hint.tone : "";
    byId("status").textContent = state.dropping
        ? steady ? "Confirmando estabilidade…" : "A torre ainda está em movimento."
        : !roomToDrop ? "Espaço ocupado. Ajuste a peça ou a câmera."
        : part.name + " · " + hint.percent + hint.status;
    byId("camera-top").setAttribute("aria-pressed", String(cameraLock === null));
    byId("camera-base").setAttribute("aria-pressed", String(cameraLock === 0));
    stability.dataset.visible = String(state.dropping);
    stabilityLabel.textContent = steady ? "ESTABILIZANDO" : "EM MOVIMENTO";
    const help = state.dropping ? state.cushioned ? "Travesseiro amorteceu a queda." : ""
        : contract === 2 ? "Desafio · Estabilize a geladeira deitada."
        : contract === 3 ? "Desafio · Apoie a prancha entre duas peças."
        : rotated && part.sideHelp ? part.sideHelp : part.help;
    byId("challenge").hidden = !active || !help;
    byId("challenge").textContent = help ?? "";
}

function sprite(context, index, x, y, width, height, angle = 0, opacity = 1) {
    const crop = crops[index];
    const texture = sheets[crop.texture ?? "Objetos"];
    context.save();
    context.translate(x, y);
    context.rotate(angle);
    context.globalAlpha = opacity;
    if (texture.complete && texture.naturalWidth > 0) {
        context.drawImage(texture, crop.x, crop.y, crop.w, crop.h, -width / 2, -height / 2, width, height);
    } else if (pieces[index].supports) {
        context.fillStyle = pieces[index].color;
        const scale = width / pieces[index].width;
        for (const part of pieces[index].supports) {
            context.fillRect((part.x - part.w / 2) * scale, (-part.y - part.h / 2) * scale, part.w * scale, part.h * scale);
        }
    } else if (pieces[index].outline) {
        const scale = width / pieces[index].width;
        context.fillStyle = pieces[index].color;
        context.beginPath();
        for (const point of pieces[index].outline) context.lineTo(point.x * scale, -point.y * scale);
        context.closePath();
        context.fill();
    } else {
        context.fillStyle = pieces[index].color;
        context.fillRect(-width / 2, -height / 2, width, height);
    }
    context.restore();
}

function miniature(context, index) {
    context.clearRect(0, 0, 120, 88);
    if (index < 0) return;
    const piece = pieces[index];
    const fit = Math.min(109 / piece.width, 80 / piece.height);
    sprite(context, index, 60, 45, piece.width * fit, piece.height * fit);
}

function geometry() {
    const w = board.clientWidth;
    const h = board.clientHeight;
    return {
        w, h, scale: Math.max(0.1, Math.min(w / 670, h / 420)),
        floor: h - Math.max(30, h * 0.11)
    };
}

function drawScenery(context, width, height, rise = 0, art = scene) {
    if (!art.complete || art.naturalWidth === 0) return;
    const scaleY = Math.max(height / art.naturalHeight, width / art.naturalWidth);
    const scaleX = Math.max(width / art.naturalWidth, scaleY * 0.85);
    const w = art.naturalWidth * scaleX;
    const h = art.naturalHeight * scaleY;
    const top = height - h + rise;
    const left = (width - w) / 2;
    if (top > 0)
        context.drawImage(art, 0, 0, art.naturalWidth, 1, left, 0, w, top + 1);
    context.drawImage(art, left, top, w, h);
}

function render() {
    const { w, h, scale, floor } = geometry();
    const ratio = Math.min(devicePixelRatio || 1, 2);
    const pixelWidth = Math.round(w * ratio);
    const pixelHeight = Math.round(h * ratio);
    if (board.width !== pixelWidth || board.height !== pixelHeight) {
        board.width = pixelWidth;
        board.height = pixelHeight;
    }
    canvas.setTransform(ratio, 0, 0, ratio, 0, 0);
    canvas.clearRect(0, 0, w, h);
    drawScenery(canvas, w, h, Math.min(h * 0.25, shift * scale * 0.43));
    const transition = (low, high) => {
        const amount = Math.max(0, Math.min(1, (shift / tower.unit - low) / (high - low)));
        return amount * amount * (3 - 2 * amount);
    };
    const skyMix = transition(0.8, 7);
    const spaceMix = transition(8.5, 14.5);
    if (skyMix > 0) {
        canvas.globalAlpha = skyMix;
        drawScenery(canvas, w, h, 0, skyArt);
    }
    if (spaceMix > 0) {
        canvas.globalAlpha = spaceMix;
        drawScenery(canvas, w, h, 0, spaceArt);
    }
    canvas.globalAlpha = 1;
    const currentRegion = spaceMix >= 0.5 ? "ESPAÇO" : skyMix >= 0.5 ? "CÉU" : "LAJE";
    if (byId("region").textContent !== currentRegion) byId("region").textContent = currentRegion;

    const state = tower.state;
    const unit = tower.unit;
    const yScreen = y => floor + (y + shift) * scale;
    const xScreen = x => w / 2 + x * scale;
    const base = pieces[5];

    const meterX = w <= 430 ? 9 : 16;
    canvas.font = "700 13px Barlow, sans-serif";
    canvas.textBaseline = "middle";
    canvas.lineWidth = 1;
    const firstMetre = Math.max(0, Math.floor(shift / unit));
    const lastMetre = Math.ceil((shift + floor / scale) / unit);
    for (let metre = firstMetre; metre <= lastMetre; metre++) {
        const y = yScreen(-metre * unit);
        if (y < 73 || y > h - 8) continue;
        canvas.fillStyle = "#251f30b8";
        canvas.fillRect(meterX, y - 8, 36, 16);
        canvas.fillStyle = "#ffe9c6";
        canvas.fillText(metre + " m", meterX + 5, y);
    }

    if (state.best > 0) {
        const y = yScreen(-state.best / 100 * unit);
        if (y > 12 && y < h) {
            canvas.strokeStyle = "#603845bd";
            canvas.setLineDash([6, 5]);
            canvas.beginPath();
            canvas.moveTo(w * 0.18, y);
            canvas.lineTo(w * 0.82, y);
            canvas.stroke();
            canvas.setLineDash([]);
            if (w >= 700) {
                canvas.fillStyle = "#322336ee";
                canvas.fillRect(meterX + 47, y - 10, 65, 20);
                canvas.fillStyle = "#ffe5af";
                canvas.fillText("RECORDE", meterX + 53, y);
            }
        }
    }
    const placement = ready() ? guidedDrop() : null;
    if (placement) {
        const x = xScreen(placement.x);
        const y = yScreen(placement.y);
        const endY = Math.min(h, yScreen(placement.contact ?? -shift + 50));
        canvas.lineWidth = 2;
        const {tone} = supportHint(placement);
        const color = tone === "good" ? "#9df1b2" : tone === "partial" ? "#ffdf94" : "#ff9783";
        canvas.strokeStyle = color;
        canvas.shadowColor = "#242035";
        canvas.shadowBlur = 3;
        canvas.setLineDash([6, 7]);
        canvas.beginPath();
        canvas.moveTo(x, Math.max(0, y));
        canvas.lineTo(x, endY);
        canvas.stroke();
        canvas.shadowBlur = 0;
        canvas.setLineDash([]);
        const part = pieces[state.current];
        if (placement.contact !== null) {
            const band = placement.band * scale;
            const span = band * placement.supported.length;
            const left = x - span / 2;
            canvas.fillStyle = "#131726e6";
            canvas.fillRect(left, endY - 8, span, 7);
            placement.supported.forEach((pad, index) => {
                canvas.fillStyle = pad ? color : "#ccd4df55";
                canvas.fillRect(left + index * band, endY - 7, band + 0.1, 5);
            });
        }
        sprite(canvas, state.current, x, y, part.width * unit * scale, part.height * unit * scale,
            rotated ? -Math.PI / 2 : 0, 0.86);
    }

    const baseContact = yScreen(base.height * unit);
    if (baseContact > 0 && baseContact < h) {
        canvas.beginPath();
        canvas.ellipse(xScreen(0), baseContact - 1, base.width * unit * scale * 0.51, Math.max(3, 7 * scale), 0, 0, Math.PI * 2);
        canvas.fillStyle = "#462b3338";
        canvas.fill();
    }
    sprite(canvas, 5, xScreen(0), yScreen(base.height * unit / 2), base.width * unit * scale, base.height * unit * scale);
    for (const item of state.pieces) {
        const { index, x, y, angle } = tower.visualPose(item);
        const part = pieces[index];
        sprite(canvas, index, xScreen(x), yScreen(y), part.width * unit * scale, part.height * unit * scale, angle);
    }
    canvas.save();
    for (const spark of sparks) {
        canvas.globalAlpha = Math.min(1, spark.life / 190);
        canvas.fillStyle = spark.color;
        const x = xScreen(spark.x);
        const y = yScreen(spark.y);
        canvas.fillRect(x - 1.6, y - 1.6, 3.2, 3.2);
    }
    canvas.restore();

    miniature(nextCanvas, state.next);
    miniature(reserveCanvas, state.reserved);
    if (state.dropping) {
        const markerY = Math.max(w < 680 ? 70 : 12, yScreen(-tower.height()) - 39);
        stability.style.transform = "translate3d(" + Math.round(w / 2 - 69.5) + "px," + Math.round(markerY) + "px,0)";
    }
}

function frame(now) {
    const elapsed = Math.min(now - previousFrame, 75);
    previousFrame = now;
    if (game.hidden) {
        requestAnimationFrame(frame);
        return;
    }
    if (ready()) {
        const direction = Number(keys.has("ArrowRight")) - Number(keys.has("ArrowLeft"));
        aim = clampAim(aim + direction * elapsed * 0.23);
    }
    if (active) {
        const direction = Number(keys.has("ArrowUp")) - Number(keys.has("ArrowDown"));
        if (direction) panCamera(direction * elapsed * 0.33);
    }
    if (active && tower.state.dropping) {
        accumulated += elapsed;
        while (accumulated >= tower.tick && tower.state.dropping) {
            tower.step();
            accumulated -= tower.tick;
        }
        if (!tower.state.dropping) {
            accumulated = 0;
            rotated = false;
            if (tower.state.reachedMilestone) {
                achievement.textContent = "12 m alcançados! Continue ou salve.";
                achievementUntil = now + 2600;
                playClip(clips.get("conquista"), 0.52);
            } else if (tower.state.earned) {
                playClip(clips.get("conquista"), 0.52);
                if (!tower.state.ended) {
                    achievement.textContent = tower.state.restored ? "Encaixe perfeito! +1 reserva" : "Encaixe perfeito!";
                    achievementUntil = now + 1850;
                }
            }
            if (tower.state.ended) finish();
        }
    }
    const achievementVisible = String(now < achievementUntil);
    if (achievement.dataset.visible !== achievementVisible)
        achievement.dataset.visible = achievementVisible;
    const { floor, scale } = geometry();
    let desiredShift = Math.max(0, tower.height() - (floor - 65) / scale);
    if (cameraLock !== null) {
        cameraLock = Math.min(cameraLock, tower.height());
        desiredShift = cameraLock;
    } else if (ready()) {
        const part = pieces[tower.state.current];
        const halfHeight = (rotated ? part.width : part.height) * tower.unit / 2;
        desiredShift = Math.max(desiredShift, -tower.releaseY(rotated) + halfHeight - (floor - 68) / scale);
    }
    shift = reducedMotion.matches ? desiredShift : shift + (desiredShift - shift) * Math.min(1, elapsed / 58);
    for (let index = sparks.length - 1; index >= 0; index--) {
        const spark = sparks[index];
        spark.x += spark.dx * elapsed;
        spark.y += spark.dy * elapsed;
        spark.dy += elapsed * 0.00083;
        spark.life -= elapsed;
        if (spark.life <= 0) sparks.splice(index, 1);
    }
    refresh();
    render();
    requestAnimationFrame(frame);
}

function clampAim(value) {
    const limit = tower.unit * 2.55;
    return Math.max(-limit, Math.min(limit, value));
}

function updateAim(event) {
    const bounds = board.getBoundingClientRect();
    aim = clampAim((event.clientX - bounds.left - bounds.width / 2) / geometry().scale);
}

board.addEventListener("pointerdown", event => {
    if (!ready() || pointer !== null || event.button !== 0) return;
    pointer = event.pointerId;
    board.setPointerCapture(pointer);
    updateAim(event);
});
board.addEventListener("pointermove", event => {
    if (pointer === event.pointerId) updateAim(event);
});
board.addEventListener("pointerup", event => {
    if (pointer !== event.pointerId) return;
    pointer = null;
    const bounds = board.getBoundingClientRect();
    if (event.clientX < bounds.left || event.clientX > bounds.right || event.clientY < bounds.top || event.clientY > bounds.bottom)
        return;
    updateAim(event);
    release();
});
board.addEventListener("pointercancel", () => { pointer = null; });
board.addEventListener("wheel", event => {
    if (!active) return;
    event.preventDefault();
    const scale = event.deltaMode === 1 ? 18 : event.deltaMode === 2 ? board.clientHeight : 1;
    panCamera(Math.max(-160, Math.min(160, -event.deltaY * scale)));
}, { passive: false });
window.addEventListener("blur", () => { keys.clear(); pointer = null; });
window.addEventListener("keydown", event => {
    if (active && ["ArrowUp", "ArrowDown", "Home", "End"].includes(event.code)) {
        event.preventDefault();
        keys.add(event.code);
        if (event.code === "Home") cameraBase();
        if (event.code === "End") cameraTop();
        return;
    }
    if (!ready() || !["Space", "ArrowLeft", "ArrowRight", "KeyR", "KeyG"].includes(event.code)) return;
    event.preventDefault();
    keys.add(event.code);
    if (event.repeat) return;
    if (event.code === "KeyR") rotate();
    if (event.code === "KeyG") reserve();
    if (event.code === "Space") release();
});
window.addEventListener("keyup", event => keys.delete(event.code));
byId("play").addEventListener("click", () => begin(true));
byId("new-sequence").addEventListener("click", () => begin());
byId("start").addEventListener("click", () => begin());
byId("back-to-menu").addEventListener("click", showMenu);
byId("rotate").addEventListener("click", rotate);
byId("reserve").addEventListener("click", reserve);
byId("sound").addEventListener("click", () => toggleSound());
byId("menu-sound").addEventListener("click", () => toggleSound(true));
byId("camera-base").addEventListener("click", cameraBase);
byId("camera-down").addEventListener("click", () => panCamera(-0.95 * tower.unit));
byId("camera-up").addEventListener("click", () => panCamera(0.95 * tower.unit));
byId("camera-top").addEventListener("click", cameraTop);
byId("drop").addEventListener("click", release);
byId("save-tower").addEventListener("click", () => { if (tower.finishRun()) finish(); });
document.addEventListener("click", event => {
    if (!menu.hidden && !event.target.closest("#menu-sound") && audioContext?.state !== "running")
        unlockSound();
}, { capture: true });
refresh();
updateSoundButtons();
unlockSound();
requestAnimationFrame(frame);
