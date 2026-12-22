import type { Vector3 } from 'three';

const N = 24, WINDOW = 0.15, SPAN = 0.04;
/**
 * Release speed for thrown things. Fingers open a few frames after the arm peaks, and a single frame of tracking is noisy,
 * so this looks for the fastest 40 ms stretch in the last 150 ms, trusting recent movement more.
 */
export class Swing {
  private readonly p = new Float32Array(N * 3); private readonly t = new Float64Array(N); private n = 0;
  add(v: Vector3, t: number): void { const i = this.n++ % N; this.p[i * 3] = v.x; this.p[i * 3 + 1] = v.y; this.p[i * 3 + 2] = v.z; this.t[i] = t; }
  clear(): void { this.n = 0; }
  release(now: number, out: Vector3): Vector3 {
    out.set(0, 0, 0); let best = 0; const first = Math.max(0, this.n - N);
    for (let e = this.n - 1; e > first; e--) {
      const b = e % N, age = now - this.t[b]!; if (age > WINDOW) break;
      let s = e - 1; while (s > first && this.t[b]! - this.t[s % N]! < SPAN) s--;
      const a = s % N, dt = this.t[b]! - this.t[a]!; if (dt < 0.004 || dt > 0.25) continue;
      const x = (this.p[b * 3]! - this.p[a * 3]!) / dt, y = (this.p[b * 3 + 1]! - this.p[a * 3 + 1]!) / dt, z = (this.p[b * 3 + 2]! - this.p[a * 3 + 2]!) / dt, k = Math.hypot(x, y, z) * (1 - age * 1.6);
      if (k > best && k < 30) { best = k; out.set(x, y, z); }
    }
    return out;
  }
}
