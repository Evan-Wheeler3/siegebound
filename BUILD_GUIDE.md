# Build and delivery

## Source and CI

Create an empty private Evan-Wheeler3/siegebound repository and grant the GitHub integration contents and workflow write access. Push main from this local repository once authorized. Enable the repository variable ENABLE_LINUX_CI=true only after checking included minutes and spending controls. This enables the Linux suite for pushes, PRs and dispatch. GitHub documents [Ubuntu and Mac runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) and [standard Linux x64 pricing](https://docs.github.com/en/billing/reference/actions-runner-pricing) of $0.006/min beyond allowances when checked. Storage and rates may vary. The account allowance endpoint returned 404. No paid capacity was ordered.

## Unity

Editor [6000.0.85f2](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.0.85f2) was listed in the release API. [URP 17.0.4](https://github.com/Unity-Technologies/Graphics/blob/6000.0/staging/Packages/com.unity.render-pipelines.universal/package.json) declares Unity 6000.0. [Entities 1.4.3](https://packages.unity.com/com.unity.entities) requires at least 2022.3 and specifies Burst 1.8.25. [Test Framework 1.4.6](https://packages.unity.com/com.unity.test-framework) lists 2019.4. These metadata checks establish minimum versions only. Resolve and review the actual lockfile before accepting this combination.

Use a dedicated trusted Mac runner with labels self-hosted, macOS and siegebound. Install the pinned Unity editor with iOS Build Support, activate an eligible [Unity license](https://unity.com/products) for the runner account, install Python 3, .NET 8 for local checks and a supported Xcode with iPhone SDK. Accept Xcode terms and select that developer directory. No runner or license is provisioned here. Set UNITY_EDITOR if outside the default Hub location.

Run Tools/ios.sh from a clean checkout or dispatch Battlefield on main from GitHub Actions after enabling Linux CI. The script generates the scene, runs Edit and Play tests, exports Metal IL2CPP and compiles unsigned arm64. Tests need a graphical Mac session. Download the Xcode project and test XML artifact. Unsigned output cannot install on iPhone.

## First physical run

On the trusted Mac, open Builds/iOS/Unity-iPhone.xcodeproj, select the Unity-iPhone target and a unique registered bundle ID in place of the provisional ID. Choose the Apple development team and automatic signing. Pair and trust the iPhone, enable Developer Mode, select it as destination and run. For an iPhone-only tester, a trusted signing operator or configured signing runner must archive and upload an approved build to App Store Connect, then invite the tester through TestFlight. Distribution requires eligible Apple Developer membership. No signing or upload is enabled. Use protected environment secrets and a temporary keychain for future automation. Never commit keys or provisioning data.
