'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const core = require('../ProxyAssistant/Core.js');

function fixture() {
    const config = core.defaultConfiguration('/Users/example');
    return { config, app: config.applications[0], proxy: config.proxies[0], metadata: { exists: true, executable: 'ChatGPT', version: '1.2.3' } };
}

test('first-run settings have only ChatGPT, no automatic startup or keyboard permissions', () => {
    const config = core.validateConfiguration(core.defaultConfiguration());
    assert.equal(config.applications.length, 1);
    assert.equal(config.applications[0].autoLaunch, false);
    assert.deepEqual(config.preferences, { launchAtLogin: false, globalShortcut: false });
});

test('proxy addresses are canonical, with explicit IPv6 brackets', () => {
    assert.equal(core.proxyURL(core.parseProxyAddress('http://LOCALHOST:07890/')), 'http://localhost:7890');
    assert.equal(core.proxyURL(core.parseProxyAddress('http://[::1]:7890')), 'http://[::1]:7890');
});

for (const address of ['socks5://127.0.0.1:7890', 'https://127.0.0.1:7890', 'http://a:b@localhost:7890',
    'http://localhost:7890/path', 'http://localhost:7890?x=y', 'http://localhost:0', 'http://localhost:65536',
    'http://localhost:1e3', 'http://localhost:7890\n', 'http://$(touch /tmp/nope):7890', 'http://999.1.1.1:7890',
    'http://[:::1]:7890', 'http://[1:2:3]:7890', 'http://[1::2::3]:7890']) {
    test('reject unsafe or unsupported proxy: ' + JSON.stringify(address), () => assert.throws(() => core.parseProxyAddress(address)));
}

test('multiple applications can reference independent or shared proxy profiles', () => {
    const { config } = fixture();
    config.proxies.push({ id: 'local-claude', name: 'Claude 入口', scheme: 'http', host: '127.0.0.1', port: 7891 });
    config.applications.push({ id: 'claude', name: 'Claude', adapter: 'claude-pending', bundlePath: '/Applications/Claude.app', proxyId: 'local-claude', autoLaunch: false });
    const validated = core.validateConfiguration(config);
    assert.equal(core.getProxy(validated, validated.applications[1]).port, 7891);
    assert.equal(core.getProxy(validated, validated.applications[0]).port, 7890);
    assert.throws(() => core.adapterFor(validated.applications[1]), /尚未适配/);
});

test('corrupt, future-version, duplicate, and broken-reference configurations are rejected', () => {
    const { config } = fixture();
    assert.throws(() => core.validateConfiguration({ ...config, schemaVersion: 99 }));
    assert.throws(() => core.validateConfiguration({ ...config, proxies: [...config.proxies, config.proxies[0]] }));
    assert.throws(() => core.validateConfiguration({ ...config, applications: [{ ...config.applications[0], proxyId: 'gone' }] }));
    assert.throws(() => core.validateConfiguration({ ...config, applications: [{ ...config.applications[0], autoLaunch: 'yes' }] }));
});

test('editing a shared proxy isolates the selected app without changing another application', () => {
    const { config } = fixture();
    config.applications.push({ id: 'claude', name: 'Claude', adapter: 'claude-pending', bundlePath: '/Applications/Claude.app', proxyId: 'local-default', autoLaunch: false });
    const original = core.copy(config);
    const changed = core.updateApplicationProxy(config, 'chatgpt', 'ChatGPT 专用', 'http://127.0.0.1:7897');
    assert.equal(core.getProxy(changed, changed.applications[0]).port, 7897);
    assert.equal(core.getProxy(changed, changed.applications[1]).port, 7890);
    assert.notEqual(changed.applications[0].proxyId, changed.applications[1].proxyId);
    assert.deepEqual(config, original);
});

test('repeated edits reuse a private profile rather than accumulating proxy entries', () => {
    const { config } = fixture();
    const changed = core.updateApplicationProxy(config, 'chatgpt', 'ChatGPT', 'http://127.0.0.1:7897');
    const again = core.updateApplicationProxy(changed, 'chatgpt', 'ChatGPT', 'http://127.0.0.1:7898');
    assert.equal(again.proxies.length, 1);
    assert.equal(core.getProxy(again, again.applications[0]).port, 7898);
});

test('launch plan uses argument arrays and process-scoped environment, keeps loopback direct', () => {
    const { app, proxy, metadata } = fixture();
    app.bundlePath = '/Applications/ChatGPT With Spaces.app';
    const plan = core.launchPlan(app, proxy, metadata);
    assert.equal(plan.executable, '/usr/bin/open');
    assert.equal(plan.arguments[1], app.bundlePath);
    assert.equal(plan.environment.HTTPS_PROXY, 'http://127.0.0.1:7890');
    assert.equal(plan.environment.NO_PROXY, 'localhost,127.0.0.1,::1');
    assert.equal(plan.environment.no_proxy, plan.environment.NO_PROXY);
    assert.ok(plan.appArguments.includes('--proxy-server=http://127.0.0.1:7890'));
    assert.ok(plan.appArguments.includes('--proxy-bypass-list=localhost;127.0.0.1;[::1]'));
    assert.equal(plan.arguments.includes('-n'), false);
    assert.equal(JSON.stringify(plan).includes('networksetup'), false);
    assert.equal(JSON.stringify(plan).includes('launchctl'), false);
});

test('a selected unrelated application cannot be launched with the ChatGPT adapter', () => {
    const { app, proxy, metadata } = fixture();
    assert.throws(() => core.launchPlan(app, proxy, { ...metadata, executable: 'Safari' }), /不是受支持/);
});

test('process identity survives helper restarts but rejects PID reuse and other entry points', () => {
    const { app, proxy, metadata } = fixture();
    const running = { pid: 42, launchTime: 123.25 };
    const receipt = { ...running, bundlePath: app.bundlePath, signature: core.fingerprint(app, proxy, metadata) };
    assert.equal(core.runtimeState(app, proxy, metadata, running, receipt).kind, 'managed');
    assert.equal(core.runtimeState(app, proxy, metadata, { ...running, launchTime: 999 }, receipt).kind, 'external');
    assert.equal(core.runtimeState(app, proxy, metadata, running, null).kind, 'external');
    assert.equal(core.runtimeState(app, proxy, metadata, null, receipt).kind, 'stopped');
});

test('proxy or app-version changes require restart without changing the existing receipt', () => {
    const { app, proxy, metadata } = fixture();
    const running = { pid: 42, launchTime: 123.25 };
    const receipt = { ...running, bundlePath: app.bundlePath, signature: core.fingerprint(app, proxy, metadata) };
    const original = core.copy(receipt);
    assert.equal(core.runtimeState(app, { ...proxy, port: 7891 }, metadata, running, receipt).kind, 'pending');
    assert.equal(core.runtimeState(app, proxy, { ...metadata, version: '2.0' }, running, receipt).kind, 'pending');
    assert.deepEqual(receipt, original);
});

test('missing applications and reserved adapters have explicit states', () => {
    const { app, proxy, metadata } = fixture();
    assert.equal(core.runtimeState(app, proxy, { exists: false }, null, null).kind, 'missing');
    assert.equal(core.runtimeState({ ...app, adapter: 'claude-pending' }, proxy, metadata, null, null).kind, 'unsupported');
    assert.throws(() => core.adapterFor({ ...app, adapter: 'constructor' }), /尚未适配/);
});

test('an HTTP challenge is distinct from a broken CONNECT tunnel', () => {
    const challenge = core.parseProbe(0, '403\n200\n0.85');
    assert.equal(challenge.ok, true);
    assert.match(challenge.message, /不代表应用/);
    assert.equal(core.parseProbe(56, '000\n407\n0.1').ok, false);
    assert.equal(core.parseProbe(60, '000\n200\n0.1').ok, false);
    assert.equal(core.parseProbe(0, '200\n000\n0.1').ok, false);
});

test('diagnostics redact credentials and API tokens', () => {
    const sanitized = core.redact('http://name:password@proxy:7890 Bearer abc123 sk-proj-abc123');
    assert.equal(sanitized.includes('password'), false);
    assert.equal(sanitized.includes('abc123'), false);
});

function addApp(config, options = {}) {
    return core.saveApplication(config, null, {
        name: 'Claude', bundlePath: '/Applications/Claude.app', adapter: 'claude',
        autoLaunch: false, proxyName: 'Claude 专用', proxyAddress: 'http://127.0.0.1:7891',
        testURL: 'https://claude.ai', ...options
    }, { exists: true, executable: options.adapter === 'environment' ? 'Native App' : 'Claude', bundleIdentifier: 'test.claude', chromium: true });
}

test('existing v1 configuration and launch records work without a migration', () => {
    const { config, app, proxy, metadata } = fixture();
    assert.deepEqual(core.validateConfiguration(config), config);
    assert.equal(core.testURLFor(app), 'https://chatgpt.com');
    assert.equal(core.launchPlan(app, proxy, metadata).signature, JSON.stringify(['chatgpt', app.bundlePath, 'http://127.0.0.1:7890', '1.2.3', 'ChatGPT']));
});

test('adding and editing a second application preserves the first app, proxy and preferences', () => {
    const { config } = fixture();
    config.preferences = { launchAtLogin: true, globalShortcut: true };
    const original = core.copy(config);
    const added = addApp(config);
    const second = added.applications[1];
    assert.deepEqual(config, original);
    assert.deepEqual(added.applications[0], original.applications[0]);
    assert.equal(core.getProxy(added, second).port, 7891);
    const edited = core.saveApplication(added, second.id, {
        name: 'Claude 工作', bundlePath: second.bundlePath, adapter: 'claude', autoLaunch: true,
        proxyName: '工作入口', proxyAddress: 'http://[::1]:8890', testURL: 'https://claude.ai/login'
    }, { exists: true, executable: 'Claude', bundleIdentifier: 'test.claude' });
    assert.equal(edited.applications.length, 2);
    assert.equal(edited.applications[1].id, second.id);
    assert.equal(edited.applications[1].autoLaunch, true);
    assert.equal(core.testURLFor(edited.applications[1]), 'https://claude.ai/login');
    assert.equal(core.getProxy(edited, edited.applications[0]).port, 7890);
    assert.deepEqual(edited.preferences, original.preferences);
});

test('duplicate paths, bundle copies, and the helper itself cannot be added', () => {
    const { config } = fixture();
    const added = addApp(config);
    assert.throws(() => addApp(added), /已经添加/);
    assert.throws(() => addApp(added, { bundlePath: '/Users/example/Claude Copy.app' }), /副本/);
    assert.throws(() => core.saveApplication(config, null, {
        name: '助手', bundlePath: '/Applications/App Proxy.app', adapter: 'environment', autoLaunch: false,
        proxyName: '代理', proxyAddress: 'http://127.0.0.1:7890', testURL: 'https://example.com'
    }, { exists: true, executable: 'applet', bundleIdentifier: 'local.appproxy.assistant' }), /助手自身/);
});

test('removal cleans only an unused app proxy and supports an empty application list', () => {
    const { config } = fixture();
    const added = addApp(config);
    const removed = core.removeApplication(added, added.applications[1].id);
    assert.deepEqual(removed, config);
    const empty = core.removeApplication(removed, 'chatgpt');
    assert.equal(empty.applications.length, 0);
    assert.equal(empty.proxies.length, 0);
    assert.equal(addApp(empty).applications.length, 1);
    added.applications[1].proxyId = added.applications[0].proxyId;
    const shared = core.removeApplication(added, 'chatgpt');
    assert.equal(core.getProxy(shared, shared.applications[0]).port, 7890);
});

test('native environment mode never adds Chromium flags or claims verified proxy routing', () => {
    const config = addApp(fixture().config, { adapter: 'environment', name: 'Native App' });
    const app = config.applications[1], proxy = core.getProxy(config, app);
    const metadata = { exists: true, executable: 'Native App', bundleIdentifier: 'test.claude', chromium: false };
    const plan = core.launchPlan(app, proxy, metadata);
    assert.equal(plan.verification, 'launch-request');
    assert.deepEqual(plan.appArguments, []);
    assert.equal(plan.arguments.includes('--args'), false);
    assert.equal(plan.environment.HTTPS_PROXY, 'http://127.0.0.1:7891');
    const running = { pid: 20, launchTime: 4 };
    const receipt = { ...running, bundlePath: app.bundlePath, signature: plan.signature, verification: plan.verification };
    assert.equal(core.runtimeState(app, proxy, metadata, running, receipt).kind, 'requested');
    assert.equal(core.runtimeState(app, { ...proxy, port: 8890 }, metadata, running, receipt).kind, 'pending');
});

test('Claude and generic Chromium modes pass scoped flags and reject incompatible metadata', () => {
    const config = addApp(fixture().config), app = config.applications[1], proxy = core.getProxy(config, app);
    const metadata = { exists: true, executable: 'Claude', chromium: true, bundleIdentifier: 'test.claude' };
    assert.ok(core.launchPlan(app, proxy, metadata).appArguments.includes('--proxy-server=http://127.0.0.1:7891'));
    assert.throws(() => core.launchPlan(app, proxy, { ...metadata, executable: 'Safari' }), /Claude/);
    const generic = { ...app, adapter: 'chromium' };
    assert.equal(core.launchPlan(generic, proxy, metadata).verification, 'arguments');
    assert.throws(() => core.launchPlan(generic, proxy, { ...metadata, chromium: false }), /未检测到/);
    assert.equal(core.runtimeState(generic, proxy, { ...metadata, chromium: false }, null, null).kind, 'incompatible');
    assert.throws(() => core.launchPlan(app, proxy, { ...metadata, bundleIdentifier: 'changed.app' }), /标识已改变/);
});

test('application inference uses executable identity and framework metadata', () => {
    assert.equal(core.suggestedAdapter({ executable: 'ChatGPT' }), 'chatgpt');
    assert.equal(core.suggestedAdapter({ executable: 'Claude' }), 'claude');
    assert.equal(core.suggestedAdapter({ executable: 'Code', chromium: true }), 'chromium');
    assert.equal(core.suggestedAdapter({ executable: 'Native App', chromium: false }), 'environment');
});

test('diagnostic URLs are app-specific HTTPS addresses and cannot contain credentials or options', () => {
    const config = addApp(fixture().config);
    assert.equal(core.testURLFor(config.applications[0]), 'https://chatgpt.com');
    assert.equal(core.testURLFor(config.applications[1]), 'https://claude.ai');
    assert.equal(core.validateTestURL('https://[::1]:8443/status'), 'https://[::1]:8443/status');
    for (const value of ['http://example.com', 'https://user:pass@example.com', '--output=/tmp/file', 'https://example.com\n', 'https://example.com?token=abc', 'https://example.com:65536', 'https://[:::1]']) {
        assert.throws(() => core.validateTestURL(value), value);
    }
});

test('application limit failures leave the original configuration intact', () => {
    const { config } = fixture();
    for (let i = 1; i < 32; i++) {
        config.applications.push({ ...config.applications[0], id: 'app-' + i, bundlePath: '/Applications/App ' + i + '.app' });
    }
    const original = core.copy(config);
    assert.throws(() => addApp(config), /最多保存/);
    assert.deepEqual(config, original);
});
