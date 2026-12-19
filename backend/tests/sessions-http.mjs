// Node 24; disposable Development database + LocalInbox only. Run alone (reads new inbox files).
import assert from 'node:assert/strict';
import { randomInt } from 'node:crypto';
import { readFile, readdir } from 'node:fs/promises';
import { join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
const inbox = process.argv[2];
assert(inbox, 'Pass the Development SMS inbox directory.');
const base = `http://127.0.0.1:${Number(process.argv[3] || 5100)}/api/v1/auth/`;
const path = 'me/sessions';
async function call(method, route, cookie, expected, body, marker = true) {
  const headers = { cookie, 'Content-Type': 'application/json' };
  if (marker) headers['X-Foxy-Store'] = '1';
  const res = await fetch(base + route, { method, headers, body: JSON.stringify(body), redirect: 'manual' });
  assert.equal(res.status, expected, `${method} ${route}: ${res.status}`);
  return res;
}
async function signIn(mobile, existing = false) {
  const files = new Set(await readdir(inbox));
  const { challengeId } = await (await call('POST', 'request', '', 200, { mobile })).json();
  const file = (await readdir(inbox)).find(f => !files.has(f));
  const code = (await readFile(join(inbox, file), 'utf8')).split(': ')[1];
  let response = await call('POST', 'verify', '', 200, { mobile, challengeId, code });
  if (!existing) {
    const { proof, version } = await response.json();
    response = await call('POST', 'register', '', 200, { mobile, challengeId, proof, version, accepted: true });
  }
  return response.headers.get('set-cookie').split(';')[0];
}
async function list(cookie) {
  const res = await call('GET', path, cookie, 200);
  assert.match(res.headers.get('cache-control'), /no-store/);
  const rows = await res.json();
  assert.equal(rows.filter(r => r.current).length, 1);
  assert(rows[0].current);
  for (const row of rows) {
    assert.deepEqual(Object.keys(row).sort(), ['createdAt','current','expiresAt','id']);
    assert(Date.parse(row.expiresAt) > Date.parse(row.createdAt));
  }
  return rows;
}
const number = () => '0912' + randomInt(10000000).toString().padStart(7, '0');
const a = number(), b = number();
assert.notEqual(a,b);
await call('GET', path, '', 401);
await call('POST', 'logout-all', '', 401);
const first = await signIn(a), other = await signIn(b);
const [own] = await list(first), [foreign] = await list(other);
await call('DELETE', `${path}/${foreign.id}`, first, 404);
await call('DELETE', `${path}/${own.id}`, first, 400, undefined, false);
await call('POST', 'logout-all', first, 400, undefined, false);
const profiles = 'me/profiles';
await call('GET', profiles, '', 401);
const initial = await (await call('GET', profiles, first, 200)).json();
assert.deepEqual(initial.profiles, []);
assert.equal(initial.contacts[0].value, '+98' + a.slice(1));
const self = { revision: initial.revision, isSelf: true, label: ' خودم ' };
await call('POST', profiles, first, 400, self, false);
await call('POST', profiles, first, 400, { ...self, label: ' ' });
await call('POST', profiles, first, 400, { ...self, label: 'x'.repeat(121) });
const created = await (await call('POST', profiles, first, 200, self)).json();
assert.equal(created.profiles[0].label, 'خودم');
await call('POST', profiles, first, 409, { ...self, revision: created.revision });
const rename = `${profiles}/${created.profiles[0].id}/label`;
const unrelated = await (await call('GET', profiles, other, 200)).json();
assert.deepEqual(unrelated.profiles, []);
await call('PUT', rename, other, 404, { revision: unrelated.revision, label: 'test' });
await call('PUT', rename, first, 409, self);
console.log('PASS: contacts, ownership, self uniqueness, label validation and stale revision. Waiting for OTP cooldown.');
await delay(61000);
const second = await signIn(a, true), otherSecond = await signIn(b, true);
const family = await (await call('POST', profiles, second, 200, { revision: created.revision, label: 'فرزند' })).json();
assert.equal(family.profiles.length, 2);
const results = await Promise.all(['من', 'پروفایل من'].map(label => fetch(base + rename, {
  method: 'PUT', headers: { cookie: first, 'Content-Type': 'application/json', 'X-Foxy-Store': '1' },
  body: JSON.stringify({ revision: family.revision, label })
})));
assert.deepEqual(results.map(r => r.status).sort(), [200,409]);
const updated = await (await call('GET', profiles, second, 200)).json();
assert.notEqual(updated.profiles[0].label, 'خودم');
assert.equal(updated.profiles[1].label, 'فرزند');
console.log('PASS: concurrent rename, family profile, both sessions preserved');
const rows = await list(second);
assert.equal(rows.length, 2);
assert.equal(rows[1].id, own.id);
await call('DELETE', `${path}/${own.id}`, second, 204);
await call('GET', 'me', first, 401);
await call('DELETE', `${path}/${own.id}`, second, 404);
assert.equal((await list(second)).length, 1);
await call('POST', 'logout-all', other, 204);
for (const cookie of [other, otherSecond]) await call('GET', 'me', cookie, 401);
const closed = await call('DELETE', `${path}/${rows[0].id}`, second, 204);
assert(closed.headers.has('set-cookie'));
await call('GET', path, second, 401);
console.log('PASS: scoped list, remote revocation, bulk logout, current logout and replay rejection');
