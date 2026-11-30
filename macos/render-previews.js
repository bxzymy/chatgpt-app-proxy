/* Append to Core.js, Platform.js and App.js; renders sample controls, not desktop screenshots. */
function run(argv) {
    var P = ProxyAssistantPlatform, C = ProxyAssistantCore;
    var output = String(argv[0] || '');
    if (output.charAt(0) !== '/') { throw new Error('Provide an absolute output directory'); }
    var directory = P.string($.NSTemporaryDirectory()) + 'app-proxy-preview-' + P.string($.NSUUID.UUID.UUIDString);
    var originalMetadata = P.metadata, originalRunning = P.runningApplications;
    try {
        var config = C.saveApplication(C.defaultConfiguration(), null, {
            name: 'Claude', bundlePath: '/Applications/Claude.app', adapter: 'claude', autoLaunch: false,
            proxyName: 'Claude 专用代理', proxyAddress: 'http://127.0.0.1:7891', testURL: 'https://claude.ai'
        }, { exists: true, executable: 'Claude', bundleIdentifier: 'example.claude' });
        new P.Store(directory).save(config);
        // All visible statuses and metadata below are isolated sample data; no live checks run.
        P.metadata = function (path) { return { exists: true, executable: path.indexOf('Claude') !== -1 ? 'Claude' : 'ChatGPT', bundleIdentifier: path.indexOf('Claude') !== -1 ? 'example.claude' : 'example.chatgpt', version: '示例', chromium: true }; };
        P.runningApplications = function () { return []; };
        $.NSApplication.sharedApplication.setActivationPolicy($.NSApplicationActivationPolicyAccessory);
        $.NSApplication.sharedApplication.appearance = $.NSAppearance.appearanceNamed($.NSAppearanceNameAqua);
        appProxyAssistant = new AppProxyAssistant(directory, true);
        P.mkdir(output);
        apCaptureView(appProxyAssistant.panelView, output + '/panel.png');
        appProxyAssistant.appChooser.selectItemAtIndex(1);
        // Avoid selectApplication(), which would schedule real TCP checks.
        appProxyAssistant.currentIndex = 1;
        appProxyAssistant.refresh();
        appProxyAssistant.showSettings();
        appProxyAssistant.showDiagnostics();
        apCaptureView(appProxyAssistant.settings.window.contentView, output + '/settings.png');
        apCaptureView(appProxyAssistant.diagnostics.window.contentView, output + '/diagnostics.png');
        return JSON.stringify({ version: C.VERSION, previewDirectory: output, applications: config.applications.length, networkChecks: false });
    } finally {
        P.metadata = originalMetadata; P.runningApplications = originalRunning;
        if (appProxyAssistant) { $.NSStatusBar.systemStatusBar.removeStatusItem(appProxyAssistant.statusItem); }
        $.NSFileManager.defaultManager.removeItemAtPathError(directory, null);
    }
}
