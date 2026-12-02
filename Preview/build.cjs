const fs = require("node:fs");
const path = require("node:path");

const root = path.resolve(__dirname, "..");
const sources = path.join(root, "Assets", "Resources");
const read = file => fs.readFileSync(path.join(__dirname, file), "utf8");
const data = file => JSON.parse(fs.readFileSync(path.join(sources, file), "utf8"));
const png = file => "data:image/png;base64," + fs.readFileSync(path.join(sources, file)).toString("base64");
const catalog = data("Pecas.json");
const atlas = data("Atlas.json");
const audio = Object.fromEntries([...new Set(["conquista", ...catalog.pieces.flatMap(piece => piece.sound ? [piece.sound] : [])])]
    .map(name => [name, fs.readFileSync(path.join(sources, "Sons", name + ".wav")).toString("base64")]));
const assets = {
    ...catalog,
    ...atlas,
    background: png("Laje.png"),
    sky: png("Ceu.png"),
    space: png("Espaco.png"),
    cover: png("Capa.png"),
    textures: Object.fromEntries([...new Set(atlas.crops.map(crop => crop.texture || "Objetos"))]
        .map(name => [name, png(name + ".png")])),
    audio,
    music: Object.fromEntries(["menu", "partida"].map(name =>
        [name, fs.readFileSync(path.join(sources, "Sons", name + ".wav")).toString("base64")]))
};
const fonts = path.join(sources, "Fontes");
const theme = "/*\n" + fs.readFileSync(path.join(fonts, "OFL-Barlow.txt"), "utf8") + "\n*/\n"
    + read("theme.css").replace(/font:([A-Za-z-]+\.ttf)/g,
        (_, name) => "data:font/ttf;base64," + fs.readFileSync(path.join(fonts, name)).toString("base64"));
const script = "const gameAssets = " + JSON.stringify(assets) + ";\n" + read("physics.js") + "\n" + read("game.js");
const libraries = "/*\n" + read("MATTER-LICENSE.txt") + "\n*/\n" + read("matter.min.js");
const html = read("index.html")
    .replace('<style id="game-theme"></style>', () => "<style>\n" + theme + "\n</style>")
    .replace('<script id="game-libraries"></script>', () => "<script>\n" + libraries + "\n</script>")
    .replace('<script id="game-code"></script>', () => "<script>\n" + script + "\n</script>");
const output = path.join(root, "Build");
fs.mkdirSync(output, { recursive: true });
fs.writeFileSync(path.join(output, "Torre-de-Gambiarra-teste.html"), html);
