const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../../frontend/JoyleeBook.Web/wwwroot/js/theme.js'), 'utf8');

function boot(saved, systemDark = false, blocked = false) {
    const events = {};
    const mediaEvents = {};
    const media = { matches: systemDark, addEventListener: (name, fn) => mediaEvents[name] = fn };
    const document = { documentElement: { dataset: {}, style: {} } };
    const storage = { value: saved, getItem() { if (blocked) throw Error('blocked'); return this.value; }, setItem(key, value) { if (blocked) throw Error('blocked'); this.value = value; } };
    const window = { matchMedia: () => media, addEventListener: (name, fn) => events[name] = fn };
    vm.runInNewContext(source, { window, document, localStorage: storage });
    return { window, document, storage, media, events, mediaEvents };
}

test('saved dark mode is applied before Blazor connects and persists across reload', () => {
    const app = boot('dark', false);
    assert.equal(app.document.documentElement.dataset.theme, 'dark');
    assert.equal(app.document.documentElement.style.colorScheme, 'dark');
    app.window.joyleeTheme.set('light');
    assert.equal(boot(app.storage.value, true).document.documentElement.dataset.theme, 'light');
});

test('system changes notify circuit while an explicit theme remains stable', () => {
    const app = boot('system');
    const calls = [];
    app.window.joyleeTheme.connect({ invokeMethodAsync: (...args) => { calls.push(args); return Promise.resolve(); } });
    app.media.matches = true;
    app.mediaEvents.change();
    assert.equal(app.document.documentElement.dataset.theme, 'dark');
    assert.deepEqual(calls[0], ['ThemeChanged', 'system', true]);
    app.window.joyleeTheme.set('light');
    app.mediaEvents.change();
    assert.equal(app.document.documentElement.dataset.theme, 'light');
    app.window.joyleeTheme.disconnect();
    const count = calls.length;
    app.mediaEvents.change();
    assert.equal(calls.length, count);
});

test('blocked storage and corrupt preference fall back without breaking UI', () => {
    const app = boot('anything', true, true);
    assert.equal(app.document.documentElement.dataset.theme, 'dark');
    app.window.joyleeTheme.set('light');
    assert.equal(app.document.documentElement.dataset.theme, 'light');
    assert.equal(boot('anything', true).document.documentElement.dataset.theme, 'dark');
});

test('storage updates from another tab synchronize and clear returns to system', () => {
    const app = boot('light', true);
    app.events.storage({ key: 'joyleebook-theme', newValue: 'dark' });
    assert.equal(app.document.documentElement.dataset.theme, 'dark');
    app.events.storage({ key: null, newValue: null });
    assert.equal(app.window.joyleeTheme.connect(undefined).preference, 'system');
});
