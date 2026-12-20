# Web app

Serve docs as a static site over HTTPS or localhost. For development use python3 -m http.server 3000 --directory docs. The published build includes its framework in docs/_framework and keeps docs/.nojekyll so Pages serves the underscore directory. Use a server supporting application/wasm.

Run Web/build.sh after C# changes with .NET SDK 8.0.428, Bash and Python 3. Review and commit the resulting browser distribution. After changes limited to web assets run python3 Web/cache.py to refresh the offline cache revision. Close old tabs to let the new worker activate. Web/smoke.py runs a local mobile viewport test using Playwright. Set ENGINE=webkit or chromium and optionally BROWSER_PATH to a compatible executable.

The remaining sections cover the separate native project only.

# Build and delivery

## iPhone-directed workflow

From the phone, [Battlefield runs](https://github.com/Evan-Wheeler3/siegebound/actions/workflows/validate.yml) show the simulation and iphone-api checks. Both run on normal pushes. The latter downloads the official pinned iOS module, checks its digest, extracts the ARM64 device references and compiles the player code. No Unity assets or reference libraries are uploaded. Run Tools/check-iphone.sh on Linux with .NET 8 for the same check.

Manual dispatch on main also requests the iOS job. That job requires a provisioned licensed Mac runner. It stops at unsigned Xcode validation. No personal desktop interaction is part of the phone testing path. A cloud signing and TestFlight workflow remains to be provisioned with authorized Apple credentials before any install. No game distribution is enabled.

## Source and CI

The public repository uses standard GitHub-hosted Linux CI on pushes, PRs and dispatch. If made private, check billing before setting ENABLE_LINUX_CI=true. GitHub documents [Ubuntu and Mac runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) and [standard Linux x64 pricing](https://docs.github.com/en/billing/reference/actions-runner-pricing) of $0.006/min beyond allowances when checked. Storage and rates may vary. The account allowance endpoint returned 404. No paid capacity was ordered.

## Unity

Editor [6000.0.85f2](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.0.85f2) was listed in the release API. [URP 17.0.4](https://github.com/Unity-Technologies/Graphics/blob/6000.0/staging/Packages/com.unity.render-pipelines.universal/package.json) declares Unity 6000.0. [Entities 1.4.3](https://packages.unity.com/com.unity.entities) requires at least 2022.3 and specifies Burst 1.8.25. [Test Framework 1.4.6](https://packages.unity.com/com.unity.test-framework) lists 2019.4. These metadata checks establish minimum versions only. Resolve and review the actual lockfile before accepting this combination.

Use a dedicated trusted Mac runner with labels self-hosted, macOS and siegebound. Install the pinned Unity editor with iOS Build Support, activate an eligible [Unity license](https://unity.com/products) for the runner account, install Python 3, .NET 8 for local checks and a supported Xcode with iPhone SDK. Accept Xcode terms and select that developer directory. No runner or license is provisioned here. Set UNITY_EDITOR if outside the default Hub location.

Run Tools/ios.sh from a clean checkout or dispatch Battlefield on main from GitHub Actions with Linux CI enabled. The script generates the scene, runs Edit and Play tests, exports Metal IL2CPP and compiles unsigned arm64. Tests need a graphical Mac session. Download the Xcode project and test XML artifact. Unsigned output cannot install on iPhone.

## First physical run

Once a trusted build operator has an approved distribution archive, use an authorized App Store Connect account for TestFlight and accept the invitation on iPhone. Keep signing credentials in protected secrets and use an ephemeral keychain. Do not paste keys into chat or commit them.
