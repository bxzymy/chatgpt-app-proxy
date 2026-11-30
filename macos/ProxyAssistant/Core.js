/* Shared, side-effect-free model. Runs in JavaScriptCore (JXA) and Node.js tests. */
var ProxyAssistantCore = (function () {
    'use strict';

    var SCHEMA_VERSION = 1;
    var VERSION = '1.1.0';
    var LOOPBACK = 'localhost,127.0.0.1,::1';
    function chromiumArguments(url) {
        return ['--proxy-server=' + url, '--proxy-bypass-list=localhost;127.0.0.1;[::1]', '--disable-quic'];
    }
    var ADAPTERS = {
        chatgpt: {
            name: 'ChatGPT', description: '传入 Chromium 代理参数和环境变量；请在代理客户端核对实际流量。',
            testURL: 'https://chatgpt.com',
            executableNames: ['ChatGPT'],
            arguments: chromiumArguments
        },
        claude: {
            name: 'Claude（实验性）', description: '使用 Chromium 参数和环境变量；Claude 各项功能的兼容性需实际验证。',
            testURL: 'https://claude.ai', executableNames: ['Claude'], arguments: chromiumArguments
        },
        chromium: {
            name: 'Electron / Chromium（通用）', description: '适用于接受 Chromium 代理参数的应用；内置网络组件可能绕过这些参数。',
            testURL: 'https://example.com', arguments: chromiumArguments
        },
        environment: {
            name: '仅环境变量（兼容性待验证）', description: '仅传入 HTTP_PROXY 等环境变量；应用可以忽略它们，助手无法确认其采用情况。',
            testURL: 'https://example.com', arguments: function () { return []; }
        }
    };

    function fail(message) { throw new Error(message); }
    function copy(value) { return JSON.parse(JSON.stringify(value)); }
    function text(value, label, maximum) {
        if (typeof value !== 'string' || !value.trim() || value.length > maximum || /[\x00-\x1f\x7f]/.test(value)) {
            fail(label + '无效');
        }
        return value.trim();
    }
    function identifier(value, label) {
        if (typeof value !== 'string' || !/^[a-z][a-z0-9-]{0,63}$/.test(value)) { fail(label + '无效'); }
        return value;
    }
    function validatePort(value) {
        var raw = String(value);
        if (!/^\d{1,5}$/.test(raw) || Number(raw) < 1 || Number(raw) > 65535) {
            fail('端口必须是 1–65535 之间的整数');
        }
        return Number(raw);
    }
    function validateHost(value) {
        var host = text(value, '代理主机', 253);
        if (host.charAt(0) === '[' && host.charAt(host.length - 1) === ']') { host = host.slice(1, -1); }
        if (host.indexOf(':') !== -1) {
            if (!/^[0-9a-f:]+$/i.test(host) || (host.match(/:/g) || []).length < 2 || host.length > 39) {
                fail('IPv6 代理地址无效');
            }
            var compressed = host.split('::');
            var groups = compressed.map(function (part) { return part ? part.split(':') : []; });
            var validGroups = groups.every(function (parts) { return parts.every(function (part) { return /^[0-9a-f]{1,4}$/i.test(part); }); });
            var count = groups.reduce(function (sum, parts) { return sum + parts.length; }, 0);
            if (!validGroups || compressed.length > 2 || (compressed.length === 1 ? count !== 8 : count >= 8)) { fail('IPv6 代理地址无效'); }
        } else {
            if (!host.split('.').every(function (part) {
                return part.length > 0 && part.length < 64 && /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/i.test(part);
            })) { fail('请填写主机名或 IP 地址，不要包含协议、路径或账号密码'); }
            if (/^[0-9.]+$/.test(host) && (host.split('.').length !== 4 || host.split('.').some(function (part) { return Number(part) > 255; }))) {
                fail('IPv4 代理地址无效');
            }
        }
        return host.toLowerCase();
    }
    function proxyURL(proxy) {
        if (proxy.scheme !== 'http') { fail('支持 HTTP／Mixed 代理入口，请使用 http:// 地址'); }
        var host = validateHost(proxy.host);
        return 'http://' + (host.indexOf(':') === -1 ? host : '[' + host + ']') + ':' + validatePort(proxy.port);
    }
    function parseProxyAddress(value) {
        var address = text(value, '代理地址', 320);
        var match = /^http:\/\/(\[[0-9a-f:]+\]|[^:/?#@\s]+):(\d{1,5})\/?$/i.exec(address);
        if (!match) { fail('请输入完整 HTTP 代理地址，例如 http://127.0.0.1:7890（不包含账号密码或路径）'); }
        var result = { scheme: 'http', host: validateHost(match[1]), port: validatePort(match[2]) };
        proxyURL(result);
        return result;
    }
    function validateBundlePath(value) {
        var path = text(value, '应用路径', 2048);
        if (path.charAt(0) !== '/' || !/\.app\/?$/i.test(path)) { fail('请选择完整的 .app 应用'); }
        return path.replace(/\/$/, '');
    }
    function validateTestURL(value) {
        var url = text(value, 'HTTPS 测试地址', 1024);
        var match = /^https:\/\/(\[[0-9a-f:]+\]|[a-z0-9.-]+)(?::(\d{1,5}))?(\/[^\s?#]*)?$/i.exec(url);
        if (!match) { fail('测试地址必须是 HTTPS 网址，不包含账号密码、查询参数或片段'); }
        validateHost(match[1]);
        if (match[2]) { validatePort(match[2]); }
        return url;
    }
    function defaultConfiguration(home) {
        return {
            schemaVersion: SCHEMA_VERSION,
            proxies: [{ id: 'local-default', name: '本地代理', scheme: 'http', host: '127.0.0.1', port: 7890 }],
            applications: [{ id: 'chatgpt', name: 'ChatGPT', adapter: 'chatgpt', bundlePath: '/Applications/ChatGPT.app', proxyId: 'local-default', autoLaunch: false }],
            preferences: { launchAtLogin: false, globalShortcut: false }
        };
    }
    function validateConfiguration(input) {
        if (!input || input.schemaVersion !== SCHEMA_VERSION) { fail('配置版本不受支持；请保留原文件并使用兼容版本'); }
        var config = copy(input);
        if (!Array.isArray(config.proxies) || config.proxies.length > 32 ||
            !Array.isArray(config.applications) || config.applications.length > 32) { fail('最多保存 32 个应用和 32 个代理入口'); }
        var proxyIds = Object.create(null), appIds = Object.create(null), paths = Object.create(null), bundles = Object.create(null);
        config.proxies.forEach(function (proxy) {
            identifier(proxy.id, '代理 ID');
            if (proxyIds[proxy.id]) { fail('代理 ID 重复'); }
            proxyIds[proxy.id] = true;
            proxy.name = text(proxy.name, '代理名称', 64);
            proxy.host = validateHost(proxy.host);
            proxy.port = validatePort(proxy.port);
            proxyURL(proxy);
        });
        config.applications.forEach(function (app) {
            identifier(app.id, '应用 ID');
            identifier(app.adapter, '适配器 ID');
            if (appIds[app.id]) { fail('应用 ID 重复'); }
            appIds[app.id] = true;
            app.name = text(app.name, '应用名称', 64);
            app.bundlePath = validateBundlePath(app.bundlePath);
            if (paths[app.bundlePath]) { fail('同一个应用已经添加，请编辑已有配置'); }
            paths[app.bundlePath] = true;
            if (app.bundleIdentifier) {
                app.bundleIdentifier = text(app.bundleIdentifier, '应用标识', 255);
                var bundleId = app.bundleIdentifier.toLowerCase();
                if (bundleId === 'local.appproxy.assistant') { fail('不能把助手自身添加为目标应用'); }
                if (bundles[bundleId]) { fail('此应用的另一个副本已经添加，无法为同一应用的副本隔离代理'); }
                bundles[bundleId] = true;
            }
            if (app.testURL !== undefined) { app.testURL = validateTestURL(app.testURL); }
            if (!proxyIds[app.proxyId]) { fail(app.name + '引用了不存在的代理配置'); }
            if (typeof app.autoLaunch !== 'boolean') { fail('应用自动启动设置无效'); }
        });
        if (!config.preferences || typeof config.preferences.launchAtLogin !== 'boolean' || typeof config.preferences.globalShortcut !== 'boolean') { fail('助手偏好设置无效'); }
        return config;
    }
    function getProxy(config, app) {
        var proxy = config.proxies.filter(function (item) { return item.id === app.proxyId; })[0];
        if (!proxy) { fail('找不到此应用的代理配置'); }
        return proxy;
    }
    function updateApplicationProxy(input, appId, name, address) {
        var config = copy(input);
        var app = config.applications.filter(function (item) { return item.id === appId; })[0];
        if (!app) { fail('找不到此应用配置'); }
        var endpoint = parseProxyAddress(address);
        var proxy = getProxy(config, app);
        if (config.applications.filter(function (item) { return item.proxyId === proxy.id; }).length > 1) {
            var base = app.id.slice(0, 48) + '-proxy', id = base, suffix = 1;
            while (config.proxies.some(function (item) { return item.id === id; })) { id = base + '-' + suffix; suffix += 1; }
            proxy = { id: id };
            config.proxies.push(proxy);
            app.proxyId = id;
        }
        proxy.name = name; proxy.scheme = endpoint.scheme; proxy.host = endpoint.host; proxy.port = endpoint.port;
        return validateConfiguration(config);
    }
    function adapterFor(app) {
        if (!supportsAdapter(app.adapter)) { fail('此应用尚未适配；请在配置中选择受支持的启动方式'); }
        var adapter = ADAPTERS[app.adapter];
        return adapter;
    }
    function supportsAdapter(id) { return Object.prototype.hasOwnProperty.call(ADAPTERS, id); }
    function suggestedAdapter(metadata) {
        if (metadata.executable === 'ChatGPT') { return 'chatgpt'; }
        if (metadata.executable === 'Claude') { return 'claude'; }
        return metadata.chromium ? 'chromium' : 'environment';
    }
    function testURLFor(app) { return validateTestURL(app.testURL || adapterFor(app).testURL); }
    function validateLaunchTarget(app, metadata) {
        var adapter = adapterFor(app);
        if (!metadata || !metadata.exists || !metadata.executable || /[\/\\\x00-\x1f]/.test(metadata.executable) || /^\.{1,2}$/.test(metadata.executable)) { fail('找不到有效的 .app 可执行文件，请重新选择应用'); }
        if (metadata.bundleIdentifier === 'local.appproxy.assistant') { fail('不能把助手自身添加为目标应用'); }
        if (adapter.executableNames && adapter.executableNames.indexOf(metadata.executable) === -1) { fail('所选应用不是受支持的 ' + (app.adapter === 'chatgpt' ? 'ChatGPT' : 'Claude') + '.app；请更换启动方式'); }
        if (app.adapter === 'chromium' && !metadata.chromium) { fail('未检测到 Electron / Chromium 框架。请使用“仅环境变量”，并验证应用是否支持代理。'); }
        if (app.bundleIdentifier && metadata.bundleIdentifier !== app.bundleIdentifier) { fail('所选应用的标识已改变，请重新选择并保存配置'); }
        return adapter;
    }
    function uniqueId(items, base) {
        var id = base, suffix = 2;
        while (items.some(function (item) { return item.id === id; })) { id = base + '-' + suffix; suffix += 1; }
        return id;
    }
    function saveApplication(input, appId, details, metadata) {
        var config = copy(input);
        var app = appId ? config.applications.filter(function (item) { return item.id === appId; })[0] : null;
        if (appId && !app) { fail('找不到此应用配置'); }
        if (!app) {
            var appIdBase = 'app-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 8);
            app = { id: uniqueId(config.applications, appIdBase), proxyId: uniqueId(config.proxies, appIdBase + '-proxy') };
            config.proxies.push({ id: app.proxyId, name: '本地代理', scheme: 'http', host: '127.0.0.1', port: 7890 });
            config.applications.push(app);
        }
        app.name = details.name;
        app.bundlePath = validateBundlePath(details.bundlePath);
        app.adapter = details.adapter;
        app.autoLaunch = details.autoLaunch;
        app.testURL = validateTestURL(details.testURL);
        app.bundleIdentifier = metadata.bundleIdentifier || '';
        validateLaunchTarget(app, metadata);
        return updateApplicationProxy(config, app.id, details.proxyName, details.proxyAddress);
    }
    function removeApplication(input, appId) {
        var config = copy(input);
        var app = config.applications.filter(function (item) { return item.id === appId; })[0];
        if (!app) { fail('找不到此应用配置'); }
        config.applications = config.applications.filter(function (item) { return item.id !== appId; });
        if (!config.applications.some(function (item) { return item.proxyId === app.proxyId; })) {
            config.proxies = config.proxies.filter(function (item) { return item.id !== app.proxyId; });
        }
        return validateConfiguration(config);
    }
    function fingerprint(app, proxy, metadata) {
        return JSON.stringify([app.adapter, app.bundlePath, proxyURL(proxy), String(metadata.version || ''), String(metadata.executable || '')]);
    }
    function launchPlan(app, proxy, metadata) {
        var adapter = validateLaunchTarget(app, metadata);
        var path = validateBundlePath(app.bundlePath);
        var url = proxyURL(proxy);
        var environment = {
            HTTP_PROXY: url, HTTPS_PROXY: url, ALL_PROXY: url,
            http_proxy: url, https_proxy: url, all_proxy: url,
            NO_PROXY: LOOPBACK, no_proxy: LOOPBACK
        };
        var args = ['-a', path, '--stdin', '/dev/null', '--stdout', '/dev/null', '--stderr', '/dev/null'];
        Object.keys(environment).forEach(function (key) { args.push('--env', key + '=' + environment[key]); });
        var appArguments = adapter.arguments(url);
        if (appArguments.length) { args.push('--args'); args = args.concat(appArguments); }
        return { executable: '/usr/bin/open', arguments: args, environment: environment, appArguments: appArguments, verification: appArguments.length ? 'arguments' : 'launch-request', signature: fingerprint(app, proxy, metadata) };
    }
    function sameProcess(receipt, running, app) {
        return !!receipt && !!running && receipt.pid === running.pid && receipt.bundlePath === app.bundlePath &&
            typeof receipt.launchTime === 'number' && typeof running.launchTime === 'number' &&
            Math.abs(receipt.launchTime - running.launchTime) < 0.05;
    }
    function runtimeState(app, proxy, metadata, running, receipt) {
        if (!metadata || !metadata.exists) { return { kind: 'missing', title: '找不到应用', detail: '请在代理配置中选择 ' + app.name + ' 的 .app 文件', action: '选择应用' }; }
        if (!supportsAdapter(app.adapter)) { return { kind: 'unsupported', title: '尚未适配', detail: '请在代理配置中选择受支持的启动方式', action: '修改配置' }; }
        try { validateLaunchTarget(app, metadata); }
        catch (error) { return { kind: 'incompatible', title: '应用与启动方式不匹配', detail: error.message, action: '修改配置' }; }
        if (!running) { return { kind: 'stopped', title: '未运行', detail: '通过助手启动时应用代理配置', action: '带代理启动' }; }
        if (!sameProcess(receipt, running, app)) { return { kind: 'external', title: '运行中 · 配置未确认', detail: '此实例不在助手的启动记录中', action: '显示窗口' }; }
        if (receipt.signature !== fingerprint(app, proxy, metadata)) { return { kind: 'pending', title: '运行中 · 等待重启', detail: '配置或应用版本已改变，重启后应用', action: '显示窗口' }; }
        if (app.adapter === 'environment') { return { kind: 'requested', title: '运行中 · 已请求代理启动', detail: '仅环境变量；应用是否采用需在代理客户端核对', action: '显示窗口' }; }
        return { kind: 'managed', title: '运行中 · 已按配置启动', detail: '实际流量请在代理客户端中核对', action: '显示窗口' };
    }
    function parseProbe(exitCode, output) {
        var lines = String(output || '').trim().split(/\r?\n/);
        var http = Number(lines[0]) || 0;
        var connect = Number(lines[1]) || 0;
        var seconds = Number(lines[2]) || 0;
        if (exitCode === 0 && connect === 200 && http >= 100 && http <= 599) {
            return { ok: true, httpStatus: http, connectStatus: connect, seconds: seconds, message: '代理 HTTPS 通道可用；目标返回 HTTP ' + http + '。这不代表应用的全部流量已走代理。' };
        }
        if (connect === 407) { return { ok: false, message: '代理要求身份认证，暂不支持认证代理。' }; }
        if (connect === 200) { return { ok: false, message: '已连接代理，但目标请求或 TLS 验证没有完成（退出码 ' + exitCode + '）。' }; }
        return { ok: false, message: '代理 HTTPS 测试失败（退出码 ' + exitCode + '）；请检查代理入口与客户端规则。' };
    }
    function redact(value) {
        return String(value).replace(/(https?:\/\/)[^\s/@]+@/gi, '$1[已隐藏]@')
            .replace(/\bBearer\s+[A-Za-z0-9._~+\/-]+/gi, 'Bearer [已隐藏]')
            .replace(/\bsk-[A-Za-z0-9_-]+/g, '[已隐藏密钥]');
    }
    return {
        SCHEMA_VERSION: SCHEMA_VERSION, VERSION: VERSION, ADAPTERS: ADAPTERS,
        copy: copy, validatePort: validatePort, validateHost: validateHost,
        proxyURL: proxyURL, parseProxyAddress: parseProxyAddress, validateBundlePath: validateBundlePath, validateTestURL: validateTestURL,
        defaultConfiguration: defaultConfiguration, validateConfiguration: validateConfiguration,
        getProxy: getProxy, updateApplicationProxy: updateApplicationProxy, adapterFor: adapterFor, supportsAdapter: supportsAdapter, fingerprint: fingerprint,
        suggestedAdapter: suggestedAdapter, testURLFor: testURLFor, validateLaunchTarget: validateLaunchTarget,
        saveApplication: saveApplication, removeApplication: removeApplication,
        launchPlan: launchPlan, sameProcess: sameProcess, runtimeState: runtimeState,
        parseProbe: parseProbe, redact: redact
    };
}());
if (typeof module !== 'undefined' && module.exports) { module.exports = ProxyAssistantCore; }
