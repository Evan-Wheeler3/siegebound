# Browser Defender

The planning menu includes Update game. Open refresh.html in the same browser to replace stale cached assets without clearing saves. Local WebKit reproduced the previous garrison limit on build d3fab93, then restored wave 9 and grew from 128 to 139 troops through the updater. Linux Release passed all 48 endpoint comparisons. Physical iPhone and native Unity checks remain outstanding.

Barracks, archers and forge levels can grow past the old limits. Enemy waves grow by 143 per wave after wave 65 and enter in groups of up to 5,000. The next group waits for projectiles and fire to clear. Linux Release regression results matched all 48 prior endpoint counts. A controlled wave 65 test checked group transitions. Mobile-sized WebKit checked 130 infantry and forge level 5 after offline restore. Physical iPhone performance, extreme roster sizes and native Unity remain unverified. Memory, local storage and integer ranges remain finite.

Troops march through the keep door two at a time as space clears. Refill replaces lost guards for 50 gold, including during combat with a 15-second cooldown. Web barracks upgrades persist in version 3 saves. Older rosters retain their soldiers. Allies includes queued troops. Linux Release tests and all 48 benchmark endpoint comparisons passed. Local mobile-sized WebKit verified purchases, cooldown display, undo and offline restoration. Unity and physical iPhone remain unverified.

The roster update removes manual troop placement and preserves wounded survivors across waves. Previous saves import their troop health and classes. Native Unity and physical phone checks for this update remain outstanding.

The primary playable build is the web app in docs, ready for static hosting. It runs the existing C# rules via .NET WebAssembly, with an independent WebGL renderer and touch interface. The prior replay is at replay.html.

Chromium at 844 × 390 completed construction, recruitment, forge, save reload, pause, aiming, a first wave, portrait resize and restart. Linux WebKit and Chromium loaded the game and fired a shot after the local server was stopped. These are browser checks on Linux, with no physical iPhone performance measurements. The 48 headless reference cases still match the prior final counts. See Web/smoke.py.

# Native iPhone status

Defender is the default Unity scene mode. The iOS export targets iPhone only, landscape, Metal, ARM64 and IL2CPP. The user requested the playable loop while the original phase gates remain open. This is an unverified integration slice. No phase has been signed off.

## Executed

- The .NET 8 Linux regression suite exercised construction, recruitment, movement orders, repair, upgrade costs, cooldowns, defenses, keep capture, wall breaches and checkpoint recovery. A scripted run held three waves before falling on the fourth.
- All 48 sandbox endpoints matched the previous counts for spawned troops, survivors, projectiles and breaches.
- Player scripts compiled with the Unity 6000.0.85f2 iOS Releasearm64 managed assemblies and .NET Standard 2.1. This covers Unity-facing C# types. Editor scripts passed syntax checking only.

## Remaining

Unity editor import, URP/shader compilation, Unity Edit and Play Mode tests, IL2CPP export, Xcode, Apple signing, TestFlight and physical phone checks remain unverified. This Linux environment lacks a licensed editor, Xcode and Apple signing access. The GitHub integration returned 403 when listing Mac runners or secret names. No installation package was created. See BUILD_GUIDE.md.
