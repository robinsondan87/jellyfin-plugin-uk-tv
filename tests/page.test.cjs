// SPDX-License-Identifier: GPL-3.0-only
const test = require('node:test');
const assert = require('node:assert/strict');
const html = require('node:fs').readFileSync('src/page.html', 'utf8');
const script = html.split('<script>')[1].split('</script>')[0];

async function submit(value, kind = 'm3u', existing = false) {
    const posts = [];
    const events = {};
    const form = {
        elements: {kind: {value: kind}},
        querySelector: () => ({}),
        addEventListener: (name, handler) => { events[name] = handler; }
    };
    const page = {querySelector: key => key === '#ukAuto' ? null : key === '#ukForm' ? form : {value}, addEventListener() {}};
    const client = {
        getNamedConfiguration: async () => ({
            TunerHosts: existing ? [{Type:'m3u', Url:value}] : [],
            ListingProviders: existing ? [{Type:'xmltv', Path:value}] : []
        }),
        getUrl: path => path,
        ajax: async request => posts.push([request.url, JSON.parse(request.data)])
    };
    require('node:vm').runInNewContext(script, {URL, document:{getElementById:()=>page}, ApiClient:client});
    await events.submit({preventDefault() {}});
    return posts;
}

test('playlist uses native M3U', async () => {
    const [[route, body]] = await submit('https://example.org/list.m3u');
    assert.equal(route, 'LiveTv/TunerHosts');
    assert.equal(body.Type, 'm3u');
    assert.equal(body.Url, 'https://example.org/list.m3u');
});
test('guide uses XMLTV', async () => {
    const [[route, body]] = await submit('/data/guide.xml', 'xmltv');
    assert.equal(route, 'LiveTv/ListingProviders');
    assert.equal(body.Path, '/data/guide.xml');
    assert.equal(body.Type, 'xmltv');
});
test('never adds an exact duplicate', async () => {
    for (const kind of ['m3u','xmltv']) assert.deepEqual(await submit('/data/file', kind, true), []);
});
test('rejects invalid or unsafe input', async () => {
    for (const value of ['', 'javascript:alert(1)', '//host', '/a/../b', 'https://user:pass@example.org', 'http://example.org', 'x.m3u'])
        assert.deepEqual(await submit(value), []);
});
test('six official links open separately without a referrer', () => {
    const links = [...html.matchAll(/href="(https:[^"]+)" target="_blank" rel="noopener noreferrer"/g)];
    assert.deepEqual(links.map(m => new URL(m[1]).hostname), [
        'www.bbc.co.uk','www.itv.com','www.channel4.com','www.channel5.com','www.s4c.cymru','u.co.uk'
    ]);
});

test('guide links have unique IDs covered by the loader and use HTTPS', () => {
    const read = path => require('node:fs').readFileSync(path, 'utf8');
    const guide = read('src/guide.html').split('<script>')[1].split('</script>')[0];
    new Function(guide);
    const channels = new Function(guide.slice(guide.indexOf('const bbc ='), guide.indexOf('const clock =')) + 'return channels;')();
    const loader = read('src/Guide.cs');
    assert.equal(new Set(channels.map(c => c[1])).size, 26);
    assert.equal(channels.length, 26);
    for (const [, id, , link] of channels) {
        assert.ok(loader.includes('"' + id + '"'));
        assert.equal(new URL(link).protocol, 'https:');
    }
    assert.deepEqual(channels.slice(2, 5).map(c => new URL(c[3]).hostname),
        ['www.itv.com', 'www.channel4.com', 'www.channel5.com']);
    assert.doesNotMatch(guide, /localStorage|sessionStorage|innerHTML/);
});
