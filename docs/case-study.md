# Baristack case study

Baristack is a portrait mobile puzzle built in Unity 6.3 LTS. Tap a cup and pour matching drink layers into another cup until each filled cup contains a single drink. I used a café theme to make a familiar sorting puzzle readable at a glance. Shapes distinguish the drinks independently of color, and Reduce Motion preserves feedback while skipping shake and particles. The project ships on itch.io as WebGL and a signed Android APK. The WebGL version is also playable on my portfolio.

## One rule set for the game and the level tools

I put pour rules, win detection, star scoring, save models, and the solver in an engine-free C# assembly. Unity calls that code from its gameplay and presentation layers. The .NET test project links the same Core sources, so CI can run the puzzle tests without starting Unity. Unity’s own tests cover the scene, controls, save flow, and integration points. This split made it possible to test puzzles and check the portrait UI at their respective entry points.

The opening three levels are authored tutorials. For the rest of the 30-level catalog, a seeded generator searches for boards in a target par range. A breadth-first solver verifies a shortest solution, and the validator checks the stored par against it alongside capacity and drink counts. The shipped boards live in JSON, which makes a level reproducible without rebuilding the scene. I also played levels 1–15 in sequence. The changes in difficulty felt good, so I kept the layouts and pars.

## Platform differences and what the timings showed

The game sees interfaces for ads, saves, analytics, and configuration. Android uses Google test ads and Firebase. WebGL runs with demo ads and local settings. During QA, I published a 20-coin Hint price in Firebase and confirmed it in the Android build. A new emulator profile with the HTTP path blocked used the bundled price of 30 coins. The browser version gives reviewers a way to try the same puzzle with local services.

The first BlueStacks capture showed why the Editor and Android results needed separate records. A warmed L001 pour allocated 92 bytes in the Editor. Each of the sampled Android pour-trigger frames exceeded the one-KiB pour budget. The Android build also missed the 100 ms input feedback target, and the L030 Hint solver sample took 545.80 ms. The measured Android feedback improved after I applied the documented 60 FPS target at startup. A warmed L005 retest showed 47–76 ms for selection and 50–68 ms for the Moves counter to update after a valid pour. That retest measured input feedback. Startup, frame time, and solver time still need their own follow-up.

The WebGL release candidate reached 12.20 MiB compressed. I kept a universal Android APK for both ARM64 and ARMv7 and accepted its 43.14 MiB size for v1.0.0. The [README](../README.md#performance-snapshot) summarizes the measured results and targets.
