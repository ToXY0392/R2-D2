const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const html = fs.readFileSync(path.join(__dirname, '..', '..', 'index.html'), 'utf8');
const systemPrompt = html.match(/const SYS=`([\s\S]*?)`;/);

test('conversation prompt is concise and prioritizes Windows help', () => {
  assert.ok(systemPrompt, 'system prompt exists');
  const prompt = systemPrompt[1];
  assert.ok(prompt.length <= 1200, `system prompt is ${prompt.length} characters`);
  assert.match(prompt, /assistant calme et efficace pour Windows/);
  assert.match(prompt, /Ne pose AUCUNE question/);
  assert.match(prompt, /Star Wars.*uniquement si l’utilisateur le demande explicitement/);
  assert.match(prompt, /une à trois phrases/);
});

test('conversation context excludes old profile data and keeps only recent messages', () => {
  assert.match(html, /hist\.slice\(-12\)/);
  assert.doesNotMatch(html, /CE QUE TU SAIS DE LUI|profileText\(\)|nextPQ\(|replies%4/);
});

test('idle audio and unsolicited prompts are disabled', () => {
  assert.doesNotMatch(html, /const IDLE=|function whistle\(\)|lastAct|idleN/);
  const greetings = html.match(/const HELLO=(\[[^\n]*\]);/);
  assert.ok(greetings, 'startup greetings exist');
  assert.doesNotMatch(greetings[1], /Force|galaxie|hyperdrive/i);
  assert.doesNotMatch(greetings[1], /\?/);
  assert.doesNotMatch(html, /const ICE=|const q=ICE|secretBubble\(full\)/);
});

test('encyclopedia is attached only to Star Wars questions', () => {
  const server = fs.readFileSync(path.join(__dirname, '..', 'server.js'), 'utf8');
  const code = server.match(/const SW_TOPIC = [\s\S]*?const isStarWars = [^\n]*/)[0];
  const isStarWars = new Function(code + '; return isStarWars;')();
  assert.ok(isStarWars('Qui est le père de Luke ?'));
  assert.ok(isStarWars('Parle-moi de l’Étoile de la Mort'));
  assert.ok(!isStarWars('Comment libérer de la place sur mon disque C ?'));
  assert.ok(!isStarWars('Mon Wi-Fi coupe tout le temps sous Windows'));
});

test('a button starts a new conversation and keeps the rest', () => {
  assert.match(html, /id="newc" aria-label="Nouvelle conversation"/);
  assert.match(html, /hist\.length=0;ls\.set\('r2_hist','\[\]'\)/);
});
