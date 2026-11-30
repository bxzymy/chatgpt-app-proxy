# Building and publishing a release / 构建与发布

`VERSION` is the version authority for both native applications and package names. Current release notes are in [`releases/v1.2.0.md`](releases/v1.2.0.md). Platform package instructions are maintained under [`release/`](../release/).

## GitHub Actions

After committing and pushing a clean source tree, a manual run prepares packages without publishing:

```powershell
gh workflow run release.yml --ref main -f version=1.2.0
gh run list --workflow release.yml
# After the selected run succeeds:
gh run download <RUN_ID> --name release-v1.2.0 --dir dist/releases/v1.2.0
```

The workflow builds/tests on Windows and macOS, verifies the actual ZIP contents, checks the extracted macOS signature and both CPU slices, and collects packages from the same exact source commit. It then produces:

```text
AppProxy-1.2.0-Windows.zip
AppProxy-1.2.0-macOS-universal.zip
SHA256SUMS.txt
RELEASE_NOTES.md
```

Each ZIP includes its application, `README.md`, `README.zh-CN.md`, `LICENSE`, and `BUILD-INFO.json`. The Windows ZIP also includes the EXE hash. `BUILD-INFO.json` must identify a clean tree at the workflow commit before the final artifact is assembled. Test reports are separate artifacts; private logs and settings are excluded.

For an explicitly authorized public release, push a version tag matching `VERSION` at the intended source commit:

```powershell
git tag -a v1.2.0 <FULL_COMMIT_SHA> -m "Selective App Proxy Manager v1.2.0"
git push origin v1.2.0
```

The tag-triggered workflow validates the tag/version, builds and tests on both platforms, and assembles the packages. Its publish job creates a draft, uploads both ZIPs/checksums/notes, downloads those assets again and verifies their checksums, then publishes the release as latest. Only that job receives `contents: write` through GitHub's built-in `GITHUB_TOKEN`; no personal release credential is required. An already published release is not overwritten.

Alternatively, after a manual package-only run, an authenticated maintainer can create a reviewable draft:

```powershell
gh release create v1.2.0 --draft --target <FULL_COMMIT_SHA> --title "App Proxy v1.2.0 - Windows / macOS" --notes-file dist/releases/v1.2.0/RELEASE_NOTES.md dist/releases/v1.2.0/AppProxy-1.2.0-Windows.zip dist/releases/v1.2.0/AppProxy-1.2.0-macOS-universal.zip dist/releases/v1.2.0/SHA256SUMS.txt dist/releases/v1.2.0/RELEASE_NOTES.md
```

Manual drafts remain unpublished until the maintainer publishes them. The macOS package uses ad-hoc signing without notarization, and the Windows EXE is unsigned. No signing credentials are stored in this repository.

## Local packaging

On Windows:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\package-release.ps1
```

On macOS:

```bash
node --test macos/tests/*.test.js
bash macos/build.sh
bash macos/package-release.sh
```

The macOS build and package scripts use built-in OS tools. Node.js is needed only for developer tests, and the Linux assembly job uses its preinstalled Python standard library. End-user applications do not require either runtime.

If the Windows assistant is already running from `dist`, either quit it before rebuilding or pass `-BuildOutputDirectory <other-folder>` to the test runner. The packager accepts `-ExecutablePath <built-exe>` to package that isolated build without interrupting the running assistant.

Windows cannot produce a verified native macOS app bundle. Use the macOS job rather than renaming a source ZIP as an application release.

## 中文说明

先提交并推送完整源码。手动运行 `release.yml` 只准备下载包；获得明确发布指令后，把与 `VERSION` 一致的 `v<版本>` 标签推送到指定源码提交，即会触发构建和公开发布。Windows 和 macOS 各自在原生系统上构建与测试；收集任务校验两端包内的版本、源码提交、干净状态、ZIP 完整性和所需文件。

标签触发的发布任务使用 GitHub 内置令牌，先上传草稿附件，再重新下载核对 SHA-256，最后公开 Release；不会覆盖已公开的同版本 Release。也可下载手动任务的 `release-v1.2.0` 附件后，自行用上面的 `gh release create --draft` 命令创建草稿。程序包保留 Windows 未签名、macOS ad-hoc 签名且未 Apple 公证的说明。
