const fs = require("node:fs");
const path = require("node:path");

const rate = 24000;
const output = path.resolve(__dirname, "../Assets/Resources/Sons");
const sine = (hz, t) => Math.sin(2 * Math.PI * hz * t);
const decay = (t, seconds) => Math.exp(-t / seconds);
const voices = {
    tecido: [0.20, (t, low) => (0.52 * sine(93, t) + low * 0.7) * decay(t, 0.030)],
    madeira: [0.21, (t, low, noise) => 0.26 * noise * decay(t, 0.006)
        + (0.32 * sine(226, t) + 0.22 * sine(510, t) + low * 0.30) * decay(t, 0.027)],
    metal: [0.31, (t, low, noise) => 0.24 * sine(166, t) * decay(t, 0.027)
        + (0.20 * sine(622, t) + 0.14 * sine(1013, t) + 0.10 * sine(1711, t)) * decay(t, 0.055)
        + 0.25 * noise * decay(t, 0.009)],
    borracha: [0.24, (t, low) => (0.47 * sine(127 - 130 * t, t) + 0.22 * sine(249, t)
        + 0.19 * low) * decay(t, 0.039)],
    conquista: [0.39, t => 0.32 * sine(523.25, t) * decay(t, 0.064)
        + (t > 0.095 ? 0.32 * sine(783.99, t - 0.095) * decay(t - 0.095, 0.083)
            * Math.min(1, (t - 0.095) / 0.008) : 0)]
};

fs.mkdirSync(output, { recursive: true });
for (const [name, [length, voice]] of Object.entries(voices)) {
    const samples = Math.round(rate * length);
    const buffer = Buffer.alloc(44 + samples * 2);
    buffer.write("RIFF", 0);
    buffer.writeUInt32LE(buffer.length - 8, 4);
    buffer.write("WAVEfmt ", 8);
    buffer.writeUInt32LE(16, 16);
    buffer.writeUInt16LE(1, 20);
    buffer.writeUInt16LE(1, 22);
    buffer.writeUInt32LE(rate, 24);
    buffer.writeUInt32LE(rate * 2, 28);
    buffer.writeUInt16LE(2, 32);
    buffer.writeUInt16LE(16, 34);
    buffer.write("data", 36);
    buffer.writeUInt32LE(samples * 2, 40);

    let seed = 395217;
    let filtered = 0;
    for (let index = 0; index < samples; index++) {
        const t = index / rate;
        seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
        const noise = seed / 2147483648 - 1;
        filtered += (noise - filtered) * 0.15;
        const envelope = Math.min(1, t / 0.003, (length - t) / 0.015);
        const sample = voice(t, filtered, noise) * envelope;
        buffer.writeInt16LE(Math.round(sample * 30000), 44 + index * 2);
    }
    fs.writeFileSync(path.join(output, name + ".wav"), buffer);
}
