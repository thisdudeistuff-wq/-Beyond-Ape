import { identify } from './device.ts';

const MODE = import.meta.env.MODE;
/** `npm run build:solo`: static hosting without a game server, microphone or headset access. */
export const SOLO = MODE === 'solo';
/** Keyboard, mouse and touch play. Left out of the released game, which is for headsets only; kept for development, automated tests and the solo preview. */
export const SCREEN = SOLO || MODE === 'test' || import.meta.env.DEV;
export const DEVICE = identify(navigator.userAgent, navigator.maxTouchPoints);
