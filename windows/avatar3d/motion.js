// Times in seconds. Smooth toward the same pose at both 30 and 60 fps.
export class AvatarMotion {
  time = 0;
  mood = 'idle';
  since = 0;
  blinkAt = 1.6;
  doubleBlink = false;
  pitch = 0;
  yaw = 0;
  roll = 0;
  smile = 0;
  mouth = 0;
  gazeX = 0;
  gazeY = 0;

  step(dt, {mood, level, motion}) {
    if (mood !== this.mood) {
      this.mood = mood;
      this.since = 0;
    }
    this.since += dt;
    const speaking = mood === 'speaking';
    const listening = mood === 'listening';
    const thinking = mood === 'thinking';
    const happy = mood === 'happy';
    const ease = 1 - Math.exp(-5 * dt);
    const smile = happy ? .48 : listening ? .15 : mood === 'idle' ? .1 : 0;
    this.smile += (smile - this.smile) * ease;

    // The host supplies amplitude, not phonemes. Keep the total blend below 1.
    const open = speaking && Number.isFinite(level) ? Math.min(.82, Math.max(0, level * 5)) : 0;
    this.mouth += (open - this.mouth) * (1 - Math.exp(-dt * (open > this.mouth ? 24 : 14)));
    if (this.mouth < .001) this.mouth = 0;
    const rounded = .45 * (1 - this.mouth);
    const wide = .18 + .12 * Math.sin(12 * this.since);
    this.ou = this.mouth * rounded;
    this.ih = this.mouth * wide;
    this.aa = this.mouth * (1 - rounded - wide);

    if (!motion) {
      this.pitch = this.yaw = this.roll = this.breath = this.blink = 0;
      this.gazeX = this.gazeY = 0;
      return;
    }

    this.time += dt;
    const t = this.time;
    if (t > this.blinkAt + .5) {
      this.blinkAt = t + 1.8 + Math.random() * 3.5;
      this.doubleBlink = Math.random() < .15;
    }
    const pulse = age => Math.max(0, 1 - Math.abs(age - .085) / .085);
    const age = t - this.blinkAt;
    this.blink = Math.max(pulse(age), this.doubleBlink ? pulse(age - .26) : 0);

    const nod = listening && this.since < .62 ? .11 * Math.sin(Math.PI * this.since / .62) : 0;
    this.breath = .011 * Math.sin(t * 1.55);
    const pitch = (thinking ? -.07 : 0) + nod + this.breath + this.mouth * .035;
    const yaw = (thinking ? -.17 : listening ? .045 : 0) + .036 * Math.sin(t * .58);
    const roll = (listening ? -.09 : happy ? .085 : 0) + .022 * Math.sin(t * .87);
    this.pitch += (pitch - this.pitch) * ease;
    this.yaw += (yaw - this.yaw) * ease;
    this.roll += (roll - this.roll) * ease;
    this.gazeX += ((thinking ? -.24 : .019 * Math.sin(t * .74)) - this.gazeX) * ease;
    this.gazeY += ((thinking ? .12 : .01 * Math.sin(t * .43)) - this.gazeY) * ease;
  }
}
