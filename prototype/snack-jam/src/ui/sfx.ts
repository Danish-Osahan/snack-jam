/**
 * Synthesised sound + haptics. No audio assets: real recordings replace these function bodies.
 * ponytail: navigator.vibrate is Android-only; iOS needs the Capacitor Haptics plugin (store phase).
 */
let ctx: AudioContext | undefined;

function audio(): AudioContext | undefined {
  try {
    ctx ??= new AudioContext();
    if (ctx.state === "suspended") void ctx.resume();
    return ctx;
  } catch {
    return undefined;
  }
}

function tone(freq: number, dur: number, type: OscillatorType = "sine", vol = 0.1, slideTo = freq, delay = 0) {
  const a = audio();
  if (!a) return;
  const t = a.currentTime + delay;
  const osc = a.createOscillator();
  const gain = a.createGain();
  osc.type = type;
  osc.frequency.setValueAtTime(freq, t);
  osc.frequency.exponentialRampToValueAtTime(slideTo, t + dur);
  gain.gain.setValueAtTime(vol, t);
  gain.gain.exponentialRampToValueAtTime(0.001, t + dur);
  osc.connect(gain).connect(a.destination);
  osc.start(t);
  osc.stop(t + dur);
}

function hiss(dur: number, vol: number, freq: number) {
  const a = audio();
  if (!a) return;
  const buf = a.createBuffer(1, Math.ceil(a.sampleRate * dur), a.sampleRate);
  const d = buf.getChannelData(0);
  for (let i = 0; i < d.length; i++) d[i] = (Math.random() * 2 - 1) * (1 - i / d.length);
  const src = a.createBufferSource();
  src.buffer = buf;
  const band = a.createBiquadFilter();
  band.type = "bandpass";
  band.frequency.value = freq;
  const gain = a.createGain();
  gain.gain.value = vol;
  src.connect(band).connect(gain).connect(a.destination);
  src.start();
}

function buzz(pattern: number | number[]) {
  try {
    navigator.vibrate?.(pattern);
  } catch {
    /* not supported */
  }
}

export const sfx = {
  tap: () => tone(520, 0.05, "triangle", 0.06),
  /** One ingredient poured. `step` counts up within a move so chains rise in pitch. */
  pour(step: number) {
    hiss(0.16, 0.25, 2600);
    tone(392 * 2 ** (Math.min(step, 19) / 12), 0.09, "triangle", 0.07);
    buzz(8);
  },
  honk() {
    tone(349, 0.11, "square", 0.05);
    tone(349, 0.16, "square", 0.05, 349, 0.14);
    buzz([30, 40, 30]);
  },
  drive: () => tone(70, 0.3, "sawtooth", 0.05, 130),
  park() {
    tone(160, 0.08, "sine", 0.12, 80);
    buzz(12);
  },
  depart() {
    tone(784, 0.12, "sine", 0.1);
    tone(1175, 0.22, "sine", 0.1, 1175, 0.09);
    buzz(20);
  },
  win() {
    [523, 659, 784, 1047].forEach((f, i) => tone(f, 0.22, "triangle", 0.1, f, i * 0.11));
    buzz([20, 60, 20, 60, 60]);
  },
  lose() {
    tone(294, 0.25, "sawtooth", 0.06, 220);
    tone(220, 0.4, "sawtooth", 0.06, 147, 0.22);
    buzz(120);
  },
};
