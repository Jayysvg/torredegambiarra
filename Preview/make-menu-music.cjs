const fs = require("node:fs");
const path = require("node:path");

const rate = 22050;
const gameplay = process.argv.includes("--partida");
const beat = 60 / (gameplay ? 96 : 108);
const menuHarmony = [
    [38, 45, 53, 57, 60, 64], [43, 50, 53, 57, 59, 64],
    [36, 43, 52, 55, 59, 62], [45, 52, 55, 60, 64, 67],
    [41, 48, 52, 55, 57, 60], [43, 50, 53, 57, 59, 62],
    [40, 47, 50, 55, 59, 62], [45, 52, 55, 61, 64, 69]
];
const menuMelody = [
    [[0.75, 72], [1.50, 69], [2.50, 65], [3.30, 64]],
    [[0.60, 67], [1.75, 71], [2.50, 72]],
    [[0.50, 76], [1.20, 74], [2.75, 71], [3.4, 67]],
    [[0.75, 69], [2.0, 72], [3.0, 76]],
    [[0.5, 77], [1.5, 76], [2.25, 72], [3.25, 69]],
    [[0.5, 74], [1.65, 71], [2.55, 67]],
    [[0.7, 71], [1.75, 67], [2.6, 64], [3.35, 67]],
    [[0.55, 73], [1.70, 76], [2.70, 69]]
];
const gameHarmony = [
    [36, 43, 52, 55, 57, 62], [40, 47, 50, 55, 59, 62],
    [41, 48, 52, 55, 57, 60], [43, 50, 53, 57, 59, 64],
    [36, 43, 52, 55, 59, 62], [45, 52, 55, 59, 60, 64],
    [38, 45, 53, 57, 60, 64], [43, 50, 53, 57, 60, 64],
    [45, 52, 55, 59, 60, 64], [45, 52, 55, 59, 60, 65],
    [41, 48, 52, 55, 57, 64], [48, 55, 59, 62, 64, 67],
    [38, 45, 53, 57, 60, 64], [40, 47, 50, 55, 59, 62],
    [41, 48, 52, 55, 57, 60], [43, 50, 53, 57, 60, 62]
];
const gameMelody = [
    [[0.5, 67], [1.5, 69], [2.55, 72]], [[0.5, 71], [2.6, 67]],
    [[0.75, 69], [1.45, 72], [2.8, 76]], [[0.48, 74], [1.5, 71], [2.65, 67]],
    [[0.28, 64], [1.5, 67], [2.5, 74]], [[1.25, 72], [2.8, 69]],
    [[0.72, 65], [1.6, 69], [2.75, 72]], [[0.5, 71], [2.5, 67]],
    [[0.50, 76], [1.50, 72], [2.65, 69]], [[0.75, 77], [2.0, 76]],
    [[0.57, 72], [1.5, 69], [2.6, 67]], [[1.2, 64], [2.7, 71]],
    [[0.72, 69], [1.68, 65], [2.55, 64]], [[0.5, 67], [2.7, 74]],
    [[1.2, 72], [2.6, 76]], [[0.5, 74], [1.8, 72], [2.65, 67]]
];
const harmony = gameplay ? gameHarmony : menuHarmony;
const melody = gameplay ? gameMelody : menuMelody;
const samples = new Float32Array(Math.round(harmony.length * 4 * beat * rate));
const hz = midi => 440 * 2 ** ((midi - 69) / 12);
const sine = phase => Math.sin(2 * Math.PI * phase);
let seed = 2173;

function mix(when, duration, voice) {
    const start = Math.round(when * beat * rate);
    const count = Math.round(duration * rate);
    for (let index = 0; index < count; index++) {
        const time = index / rate;
        const envelope = Math.min(1, time / 0.006, (count - index) / (rate * 0.022));
        samples[(start + index) % samples.length] += voice(time) * envelope;
    }
}

function pluck(when, note, volume, bass = false) {
    const frequency = hz(note);
    mix(when, bass ? 0.43 : 0.58, t => {
        const phase = frequency * t;
        const attack = Math.exp(-t * 16) * (0.14 * sine(3 * phase) + 0.045 * sine(5.014 * phase));
        const sustain = Math.exp(-t * (bass ? 7.5 : 5.3)) * (sine(phase) + 0.21 * sine(2.004 * phase));
        return volume * (attack + sustain);
    });
}

function brush(when, gain, low = false) {
    let memory = 0;
    mix(when, low ? 0.12 : 0.11, time => {
        seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
        const noise = seed / 2147483648 - 1;
        memory += (noise - memory) * 0.18;
        return gain * (low ? 0.78 * sine(78 * time - 120 * time * time) + 0.45 * memory
            : noise - memory) * Math.exp(-time * (low ? 34 : 49));
    });
}

for (const [bar, notes] of harmony.entries()) {
    const start = bar * 4;
    pluck(start, notes[0], 0.29, true);
    pluck(start + 1.55, notes[1], 0.16, true);
    pluck(start + 2.25, notes[0] + 12, 0.21, true);
    pluck(start + 3.55, notes[1], 0.15, true);
    for (const offset of gameplay ? [0.52, 1.48, 2.58, 3.6] : [0.48, 1.26, 2.78, 3.54]) {
        notes.slice(2).forEach((note, index) => pluck(start + offset + index * 0.019, note, 0.088));
    }
    for (const [offset, note] of melody[bar]) {
        pluck(start + offset, note, gameplay ? 0.12 : 0.17);
        pluck(start + offset + 0.25, note, 0.035);
    }
    for (const offset of [0, 1, 2, 3]) {
        brush(start + offset, offset % 2 ? 0.032 : 0.019);
        brush(start + offset + 0.56, 0.018);
    }
    brush(start, 0.095, true);
    brush(start + 2.25, 0.073, true);
}

const wav = Buffer.alloc(44 + samples.length * 2);
wav.write("RIFF", 0);
wav.writeUInt32LE(wav.length - 8, 4);
wav.write("WAVEfmt ", 8);
wav.writeUInt32LE(16, 16);
wav.writeUInt16LE(1, 20);
wav.writeUInt16LE(1, 22);
wav.writeUInt32LE(rate, 24);
wav.writeUInt32LE(rate * 2, 28);
wav.writeUInt16LE(2, 32);
wav.writeUInt16LE(16, 34);
wav.write("data", 36);
wav.writeUInt32LE(samples.length * 2, 40);
for (const [index, sample] of samples.entries()) {
    wav.writeInt16LE(Math.round(Math.tanh(sample * 1.15) * 31500), 44 + index * 2);
}
fs.writeFileSync(path.resolve(__dirname, "../Assets/Resources/Sons", gameplay ? "partida.wav" : "menu.wav"), wav);
