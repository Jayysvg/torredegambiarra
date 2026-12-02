"use strict";

function sequenceRandom(seed) {
    let state = seed >>> 0;
    return () => {
        state = (Math.imul(1664525, state) + 1013904223) >>> 0;
        return state / 4294967296;
    };
}

function createTower(Matter, pieces, random = Math.random, onImpact) {
    const { Bodies, Body, Composite, Engine, Events, Query, Sleeping, Vector, Vertices } = Matter;
    const unit = 86;
    const tick = 1000 / 60;
    const milestone = 1200;
    const clearance = 0.26;
    const stillFrames = 90;
    const startingLives = 4;
    const supportSamples = 21;
    const profiles = new Map();
    let pendingCushion;
    const engine = Engine.create({
        enableSleeping: true, positionIterations: 12, velocityIterations: 12,
        gravity: { x: 0, y: 1.18, scale: 0.001 }
    });
    const base = pieces[5];
    const platform = Bodies.rectangle(0, base.height * unit / 2, base.width * unit, base.height * unit,
        { isStatic: true, friction: Math.min(0.98, base.grip + 0.11), frictionStatic: 2.2 });
    Composite.add(engine.world, platform);
    const state = {
        current: 0, next: 1, reserved: -1, reservesLeft: 3, lives: startingLives, best: 0, calm: 0, dropping: false,
        bestScore: 0, scoringHeight: 0, scoringPieces: 0,
        knockedOff: false, ended: false, won: false, pieces: [], turns: 0, record: [],
        cushioned: false, challenges: new Set(), earned: false, restored: false, reachedMilestone: false
    };
    const allPieces = pieces.map((_, index) => index).filter(index => index !== 5);
    let bag = allPieces.slice(2);
    let openingPiece = true;

    Events.on(engine, "collisionStart", ({ pairs }) => {
        let strongest = 0;
        let sound;
        let contact;
        const dropped = state.pieces.at(-1)?.body;
        for (const { collision } of pairs) {
            const { parentA, parentB, normal } = collision;
            const strength = Math.abs(Vector.dot(Vector.sub(parentA.velocity, parentB.velocity), normal));
            const point = collision.supports[0];
            const support = parentA === dropped ? parentB : parentB === dropped ? parentA : null;
            if (!state.cushioned && point && support?.plugin.cushions && Math.abs(normal.y) >= 0.6
                && point.y >= dropped.position.y && strength > 0.6 * unit / 60) {
                pendingCushion = { body: dropped, point: { x: point.x, y: point.y } };
            }
            const incoming = parentA.speed >= parentB.speed ? parentA : parentB;
            const material = incoming.plugin.impactSound;
            if (material && strength > strongest) {
                strongest = strength;
                sound = material;
                contact = point;
            }
        }
        if (!pendingCushion && strongest > 1.2) onImpact?.(sound, strongest * 60 / unit, contact);
    });

    function drawFromBag() {
        if (!bag.length) bag = allPieces.slice();
        const slot = openingPiece && pieces.length >= 20
            ? bag.indexOf(16 + Math.floor(random() * 2))
            : Math.floor(random() * bag.length);
        openingPiece = false;
        return bag.splice(slot, 1)[0];
    }

    function advancePiece() {
        state.current = state.next;
        state.next = drawFromBag();
    }

    function useReserve() {
        if (state.ended || state.dropping || state.reservesLeft === 0) return false;
        const previous = state.current;
        if (state.reserved < 0) advancePiece();
        else state.current = state.reserved;
        state.reserved = previous;
        state.reservesLeft--;
        return true;
    }

    function height() {
        return state.pieces.reduce((highest, item) => Math.max(highest, -item.body.bounds.min.y), 0);
    }

    function releaseY(rotated) {
        const piece = pieces[state.current];
        return -height() - ((rotated ? piece.width : piece.height) / 2 + clearance) * unit;
    }

    function placementAt(x, rotated, minHeight, maxHeight) {
        const piece = pieces[state.current];
        const halfWidth = (rotated ? piece.height : piece.width) * unit / 2;
        const halfHeight = (rotated ? piece.width : piece.height) * unit / 2;
        const padding = 2;
        const maxCenter = maxHeight - halfHeight;
        const obstacles = [];
        for (const { body } of state.pieces) {
            for (const part of body.parts.length > 1 ? body.parts.slice(1) : [body]) {
                const bounds = part.bounds;
                if (x + halfWidth + padding > bounds.min.x && x - halfWidth - padding < bounds.max.x)
                    obstacles.push(bounds);
            }
        }
        for (let center = minHeight + halfHeight; center <= maxCenter;) {
            let raised = center;
            for (const bounds of obstacles) {
                if (-center + halfHeight + padding > bounds.min.y && -center - halfHeight - padding < bounds.max.y)
                    raised = Math.max(raised, -bounds.min.y + halfHeight + padding + 1);
            }
            if (raised === center) return -center;
            center = raised;
        }
        return null;
    }

    function supportAt(x, fromY, parts) {
        let hit = null;
        for (const part of parts) {
            if (x < part.bounds.min.x || x > part.bounds.max.x) continue;
            const { vertices } = part;
            for (let index = 0; index < vertices.length; index++) {
                const a = vertices[index];
                const b = vertices[(index + 1) % vertices.length];
                if (x < Math.min(a.x, b.x) || x > Math.max(a.x, b.x) || Math.abs(b.x - a.x) < 0.001)
                    continue;
                const slope = (b.y - a.y) / (b.x - a.x);
                const y = a.y + (x - a.x) * slope;
                if (y >= fromY && (!hit || y < hit.y))
                    hit = { y, flat: Math.abs(slope) <= 0.36, center: (part.bounds.min.x + part.bounds.max.x) / 2,
                        width: part.bounds.max.x - part.bounds.min.x };
            }
        }
        return hit;
    }

    function footprint(piece, turned) {
        const band = (turned ? piece.height : piece.width) / supportSamples;
        const polygon = piece.outline?.map(({x, y}) => turned ? {x: -y, y: x} : {x, y});
        return Array.from({ length: supportSamples }, (_, index) => {
            const x = (index - (supportSamples - 1) / 2) * band;
            let bottom;
            if (piece.round) {
                bottom = -Math.sqrt(Math.max(0, (piece.width / 2) ** 2 - x * x));
            } else if (piece.supports) {
                bottom = piece.supports.reduce((edge, box) => {
                    const center = turned ? -box.y : box.x;
                    const span = turned ? box.h : box.w;
                    return Math.abs(x - center) <= span / 2
                        ? Math.min(edge, turned ? box.x - box.w / 2 : box.y - box.h / 2) : edge;
                }, Infinity);
            } else if (polygon) {
                bottom = polygon.reduce((edge, a, i) => {
                    const b = polygon[(i + 1) % polygon.length];
                    if (x < Math.min(a.x, b.x) || x > Math.max(a.x, b.x) || Math.abs(a.x - b.x) < 0.0001) return edge;
                    return Math.min(edge, a.y + (b.y - a.y) * (x - a.x) / (b.x - a.x));
                }, Infinity);
            } else {
                bottom = -(turned ? piece.width : piece.height) / 2;
            }
            return { x: x * unit, bottom: -bottom * unit };
        });
    }

    function guideAt(x, rotated, manual) {
        const piece = pieces[state.current];
        const band = (rotated ? piece.height : piece.width) * unit / supportSamples;
        const massOffset = rotated ? 0 : piece.bias * unit;
        const key = state.current * 2 + Number(rotated);
        if (!profiles.has(key)) profiles.set(key, footprint(piece, rotated));
        const profile = profiles.get(key);
        const parts = [platform, ...state.pieces.flatMap(({body}) => body.parts.length > 1 ? body.parts.slice(1) : [body])];
        const releaseAt = position => manual ? placementAt(position, rotated, manual.low, manual.high) : releaseY(rotated);
        let y = releaseAt(x);
        if (y === null) return null;
        const centerBottom = profile[(supportSamples - 1) / 2].bottom;
        const center = Number.isFinite(centerBottom) ? supportAt(x, y + centerBottom + 0.005 * unit, parts) : null;
        let aligned = false;
        if (center?.flat && center.width >= unit * 0.25) {
            const target = center.center - massOffset;
            if (Math.abs(target - x) <= unit * 0.20 && Math.abs(target) <= unit * 2.55) {
                const assisted = releaseAt(target);
                if (assisted !== null) { x = target; y = assisted; aligned = true; }
            }
        }
        let contact = null;
        let first = Infinity;
        const hits = profile.map(sample => {
            if (!Number.isFinite(sample.bottom)) return null;
            const origin = y + sample.bottom + 0.005 * unit;
            const hit = supportAt(x + sample.x, origin, parts);
            if (!hit) return null;
            const distance = hit.y - origin;
            if (distance < first) {
                first = distance;
                contact = hit.y;
            }
            return { distance, flat: hit.flat };
        });
        const supported = hits.map(hit => Boolean(hit?.flat && hit.distance <= first + 0.075 * unit));
        const coverage = supported.filter(Boolean).length / profile.filter(sample => Number.isFinite(sample.bottom)).length;
        const left = supported.indexOf(true);
        const right = supported.lastIndexOf(true);
        const balanced = left >= 0 && massOffset >= profile[left].x - band / 2 - 0.005 * unit
            && massOffset <= profile[right].x + band / 2 + 0.005 * unit;
        return { x, y, aligned, contact, supported, band, coverage, balanced };
    }

    function finishRun() {
        if (state.dropping || state.ended || state.best < milestone) return false;
        state.won = state.ended = true;
        return true;
    }

    function drop(x, rotated, y = releaseY(rotated)) {
        if (state.ended || state.dropping) return;
        const index = state.current;
        const piece = pieces[index];
        const options = {
            friction: Math.min(0.98, piece.grip + 0.11), frictionStatic: 2.2, restitution: 0,
            frictionAir: piece.round ? 0.052 : 0.020, sleepThreshold: 38
        };
        let body;
        if (piece.supports) {
            const parts = piece.supports.map(shape => Bodies.rectangle(x + shape.x * unit, y - shape.y * unit,
                shape.w * unit, shape.h * unit, options));
            body = Body.create({ ...options, parts });
            Body.setCentre(body, { x, y }, false);
        } else if (piece.outline) {
            const vertices = piece.outline.map(point => ({ x: point.x * unit, y: -point.y * unit }));
            const centre = Vertices.centre(vertices);
            body = Bodies.fromVertices(x + centre.x, y + centre.y, [vertices], options);
            Body.setCentre(body, { x, y }, false);
        } else if (piece.round) {
            body = Bodies.circle(x, y, piece.width * unit / 2, options, 30);
        } else {
            body = Bodies.rectangle(x, y, piece.width * unit, piece.height * unit, options);
        }
        body.plugin.impactSound = piece.sound;
        body.plugin.cushions = Boolean(piece.cushions);
        Body.setMass(body, piece.mass);
        if (piece.bias) Body.setCentre(body, { x: piece.bias * unit, y: 0 }, true);
        if (rotated) {
            Body.setAngle(body, -Math.PI / 2);
            if (piece.bias) Body.setPosition(body, { x, y: y - piece.bias * unit });
        }
        state.pieces.push({ index, body });
        Composite.add(engine.world, body);
        state.dropping = true;
        state.calm = 0;
        state.knockedOff = false;
        state.earned = state.restored = false;
        state.reachedMilestone = false;
        state.cushioned = false;
    }

    function challenge() {
        return state.turns >= 2 && !state.challenges.has(state.current) && (state.current === 2 || state.current === 3)
            ? state.current : -1;
    }

    function fulfilsChallenge() {
        const contract = challenge();
        const item = state.pieces[state.pieces.length - 1];
        if (!item || item.index !== contract) return false;
        const { body } = item;
        if (contract === 2) return Math.abs(Math.sin(body.angle)) > 0.96;
        if (Math.abs(Math.cos(body.angle)) < 0.98) return false;

        const plank = pieces[3];
        const other = state.pieces.filter(piece => piece !== item);
        const supportAt = side => other.filter(({ body: support }) => {
            const parts = support.parts.length > 1 ? support.parts.slice(1) : [support];
            return [0.3, 0.55, 0.8].some(offset => {
                const probe = Vector.add(body.position, Vector.rotate({
                    x: side * plank.width * unit * offset / 2,
                    y: Math.sign(Math.cos(body.angle)) * (plank.height / 2 + 0.045) * unit
                }, body.angle));
                return Query.point(parts, probe).length > 0;
            });
        });
        const left = supportAt(-1);
        const right = supportAt(1);
        // A single object touching both sides carries the plank by itself.
        return left.length > 0 && right.length > 0 && !left.some(piece => right.includes(piece));
    }

    function visualPose({ index, body }) {
        const offset = pieces[index].bias * unit;
        return { index, x: body.position.x - offset * Math.cos(body.angle),
            y: body.position.y - offset * Math.sin(body.angle), angle: body.angle };
    }

    function step() {
        if (!state.dropping || state.ended) return;
        Engine.update(engine, tick);
        if (pendingCushion) {
            const {body, point} = pendingCushion;
            Body.setVelocity(body, { x: body.velocity.x * 0.52, y: Math.max(0, body.velocity.y) * 0.48 });
            Body.setAngularVelocity(body, body.angularVelocity * 0.52);
            state.cushioned = true;
            pendingCushion = null;
            onImpact?.("tecido", 2, point);
        }
        let fell = false;
        for (let index = state.pieces.length - 1; index >= 0; index--) {
            const item = state.pieces[index];
            if (item.body.position.y > 1.55 * unit || Math.abs(item.body.position.x) > 7 * unit) {
                fell = true;
                Composite.remove(engine.world, item.body);
                state.pieces.splice(index, 1);
            }
        }
        state.knockedOff ||= fell;
        const still = state.pieces.every(({ body }) => body.isSleeping || (body.speed < 0.11 && body.angularSpeed < 0.002));
        state.calm = still && !fell ? state.calm + 1 : 0;
        if (state.calm < stillFrames) return;

        state.dropping = false;
        if (state.knockedOff) state.lives--;
        else {
            const score = Math.round(height() / unit * 100);
            if (state.best < milestone && score >= milestone) {
                state.reachedMilestone = true;
                state.lives = Math.min(startingLives, state.lives + 1);
            }
            state.best = Math.max(state.best, score);
            const points = score + 25 * state.pieces.length;
            if (points > state.bestScore || points === state.bestScore && score > state.scoringHeight) {
                state.bestScore = points;
                state.scoringHeight = score;
                state.scoringPieces = state.pieces.length;
                state.record = state.pieces.map(visualPose);
            }
            if (fulfilsChallenge()) {
                state.challenges.add(state.current);
                state.earned = true;
                state.restored = state.reservesLeft < 3;
                state.reservesLeft = Math.min(3, state.reservesLeft + 1);
            }
        }
        state.turns++;
        state.ended = state.lives === 0;
        for (const item of state.pieces) Sleeping.set(item.body, true);
        if (!state.ended) advancePiece();
    }

    return { state, unit, milestone, clearance, stillFrames, tick, startingLives, drop, step, height, releaseY,
        placementAt, guideAt, finishRun, useReserve, challenge, visualPose };
}
