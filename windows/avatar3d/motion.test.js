import test from 'node:test';
import assert from 'node:assert/strict';
import {AvatarMotion} from './motion.js';

function advance(pose, mood, frames = 60, level = 0, motion = true, fps = 60) {
  for (let i = 0; i < frames; i++) pose.step(1 / fps, {mood, level, motion});
  return pose;
}

test('mouth follows speech, never microphone activity or invalid levels', () => {
  const pose = new AvatarMotion();
  for (const mood of ['listening', 'thinking', 'idle', 'happy']) {
    assert.equal(advance(pose, mood, 10, .7).mouth, 0);
  }
  for (const level of [0, -1, undefined, NaN, Infinity]) {
    assert.equal(advance(pose, 'speaking', 10, level).mouth, 0);
  }
  assert.ok(advance(pose, 'speaking', 4, .14).mouth > .5);
  assert.equal(advance(pose, 'speaking', 30, 0).mouth, 0);
  advance(pose, 'speaking', 20, .14);
  assert.equal(advance(pose, 'listening', 30, .14).mouth, 0);
});

test('vowel weights are bounded and share one amplitude budget', () => {
  const pose = new AvatarMotion();
  for (let frame = 0; frame < 200; frame++) {
    advance(pose, 'speaking', 1, frame / 100);
    assert.ok(pose.aa >= 0 && pose.ou >= 0 && pose.ih >= 0);
    assert.ok(pose.mouth <= .82);
    assert.ok(Math.abs(pose.aa + pose.ou + pose.ih - pose.mouth) < 1e-9);
  }
});

test('listening nod settles and thinking turns smoothly toward a raised gaze', () => {
  const pose = advance(new AvatarMotion(), 'listening', 24);
  const nod = pose.pitch;
  advance(pose, 'listening');
  assert.ok(nod > .06 && pose.pitch < .03);
  const yaw = pose.yaw;
  advance(pose, 'thinking', 1);
  assert.ok(Math.abs(pose.yaw - yaw) < .03);
  advance(pose, 'thinking');
  assert.ok(pose.yaw < -.1 && pose.gazeX < -.2 && pose.gazeY > .1);
  assert.ok(advance(pose, 'happy').smile > .4);
});

test('reduced motion stops head, breathing, gaze and blink without disabling speech', () => {
  const pose = advance(new AvatarMotion(), 'thinking', 101);
  assert.ok(pose.blink > .9);
  advance(pose, 'speaking', 10, .12, false);
  for (const key of ['pitch', 'yaw', 'roll', 'breath', 'gazeX', 'gazeY', 'blink']) {
    assert.equal(pose[key], 0);
  }
  assert.ok(pose.mouth > .5);
});

test('30 and 60 fps converge on the same speaking pose', () => {
  const low = advance(new AvatarMotion(), 'speaking', 30, .09, true, 30);
  const high = advance(new AvatarMotion(), 'speaking', 60, .09);
  for (const key of ['pitch', 'yaw', 'roll', 'mouth', 'aa', 'ou', 'ih']) {
    assert.ok(Math.abs(low[key] - high[key]) < .001);
  }
});
