# NextCrime Story Mode

## Direction
An original open-world crime drama with two playable leads, recurring contacts, ambient pedestrians, NPC-driven traffic, vehicle takeover, branching conversations, optional jobs, checkpoints and a three-act campaign. It does not copy GTA characters, missions or dialogue.

## Main protagonists
- **Rafi Karim** — wheelman, instinctive, loyal, knows the back streets.
- **Kamran Aliyev** — strategist, persuasive, observant, willing to make hard choices.

Chapter metadata assigns a lead to each mission. The runtime protagonist switcher can use final Rafi/Kamran prefabs when supplied; the generated scene currently uses an articulated runtime-built character visual with separate clothing tints and HUD identity. It is still a procedural placeholder, not two bespoke rigged hero models.

## Main campaign — 30 chapters
The current first-playthrough target is 30 chapters at an estimated 20 minutes each (10 hours total), excluding optional content. This is a pacing target, not a measured or verified playtime.

### Act I — Cold Streets
1. Cold Streets
2. Two Sides of the Same Coin
3. A Favour Owed
4. The Wrong Package
5. No Witnesses
6. Night Shift
7. A Friend in Need
8. The Long Way Home
9. Broken Signals
10. Smoke Over the Harbour

### Act II — A City Divided
11. A Name on the Ledger
12. Crossed Lines
13. The Quiet Informant
14. The Price of Trust
15. Under the Overpass
16. A City Divided
17. The Other Brother
18. Loose Ends
19. The Glass Tower
20. The Last Safehouse

### Act III — No Turning Back
21. False Flags
22. The Old Crew
23. A Debt Collected
24. The Blackout
25. The Point of No Return
26. Ashes and Evidence
27. The Family Table
28. One Last Run
29. All Roads Lead Here
30. The City Remembers

Each chapter has an original briefing, lead assignment, objective label and opening conversation. Chapter 25 includes a persistent player choice. The current runtime advances from authored world objective trigger volumes; full bespoke multi-stage mission choreography, branching mission outcomes and all final dialogue scenes still need further production.

## Recurring contacts and optional jobs
- **Leyla Mammadova** — mechanic; Parts Run.
- **Murad Safarov** — neighbourhood organiser; Neighbourhood Watch.
- **Nigar Hasanli** — investigative journalist; Proof in the Dark.
- **Tural Valiyev** — former crew member; Old Crew, New Trouble.
- **Farid Gurbanov** — debt broker; Unpaid Debts.

NPC conversation offers a side job; accepting it activates its matching world objective marker. Completed optional jobs persist in PlayerPrefs and award in-game cash.

## Systems authored
- Subtitle dialogue UI with response choices and saved choice flags.
- Story campaign save, chapter progress, objective counters and completion state.
- Mission-specific objective triggers and checkpoint respawn.
- Retry checkpoint button in the Android pause menu.
- Lead selection by chapter and manual Rafi/Kamran switching from the in-game phone.
- NavMesh pedestrian route/wander behaviour, pause/look-at reaction and flee response.
- Procedural walk cycle for generated placeholder citizens.
- Eight generated traffic vehicles (six cars and two motorcycles) with waypoint routing, obstacle-aware braking and NPC driver occupants. Vehicle forward-axis alignment is consistent across Blender assets, Unity steering and waypoint traffic; vehicle colliders now use the same local +X length axis as the generated models.
- Hitscan player weapons now route damage through a shared damage interface for vehicles and generated pedestrian hitboxes; defeated pedestrians stop NavMesh movement and become physics-driven bodies. This is a basic combat reaction, not a full ragdoll system.
- Driver-side door hinge integration, NPC driver ejection, player seat transition and mobile vehicle controls. Generated Blender cars use a local +X forward axis; the Unity traffic and driving physics now align that axis with the route direction.
- Mobile settings include persistent camera sensitivity, master audio volume, HUD scaling, draggable controls, reset-to-default layout, haptics and selectable graphics tiers. The minimap shows the active chapter objective and refreshes its target at a throttled interval.
- Optional contact jobs and persistent completion/reward state.
- Opening city flyover followed by a touch-capable Story Mode / Multiplayer entry menu with a persistent EventSystem.
- Chapter objectives and checkpoints appear only for the active chapter; optional-job markers appear only after the matching job is accepted.
- Pooled warm street lighting follows the player at night to avoid enabling every point light across the full city at once.
- Static batching now recognizes the actual generated city root name.

## Generated scene assembly
The Unity editor script at client/unity/Assets/Editor/NextCrimeStoryBuild.cs creates Assets/Scenes/NextCrime_Story.unity from generated city and vehicle FBX files. It bakes a NavMesh, places 30 chapter objective locations, five recurring contacts, ambient citizens, side-job objective markers and four traffic vehicles. The generated citizens are articulated procedural characters with face, hair, clothing, shoes, capsule hitboxes, health and a lightweight walk cycle; they are not final bespoke rigged models or motion-captured performances.

The Generate NextCrime 3D city assets workflow publishes generated FBX files into the Unity Assets folders on the current branch. NextCrimeStoryScenePreprocessor automatically assembles the full authored scene before an Android build when the city FBX and required traffic vehicles are present. The lightweight fallback district is retained only for builds without the generated asset pack.

## Build
Run the GitHub Actions workflow **Build NextCrime Story Mode Android APK**. It regenerates the city and vehicle FBX assets, invokes the Unity editor build method, and uploads NextCrime-Story.apk.

The repository Actions secrets UNITY_LICENSE, UNITY_EMAIL and UNITY_PASSWORD must contain the Unity Personal .ulf file contents and the associated Unity account credentials. Create the .ulf by activating a free Personal license in Unity Hub on a computer, then add all three values under Settings -> Secrets and variables -> Actions. Do not paste passwords or license contents into chat. Without these secrets, the workflow intentionally stops before building. No Unity editor build, Android APK, device test, frame-rate test, voice recording or full campaign playthrough has yet been verified.

## Remaining production work before calling Story Mode complete
1. Replace procedural Rafi/Kamran and citizen visuals with bespoke high-detail rigged character models, facial rigs and production animation clips.
2. Record / integrate character voice acting, ambient audio, music and spatial sound.
3. Author mission-specific gameplay sequences, cutscenes, pursuits, combat, stealth, escort and branching outcomes beyond the current objective-volume framework.
4. Create bespoke interiors and enterable story locations.
5. Test NavMesh coverage, traffic collision avoidance, vehicle physics, save migration, retries and mission triggers in the actual Unity scene.
6. Run the Unity Android build, install the APK on real Android devices, profile performance and fix all build/runtime errors.
7. Implement and secure the online multiplayer service before enabling the Multiplayer menu entry.

A successful Blender export is not proof that the Unity scene or APK builds. A generated chapter list is not proof of ten hours of finished playable content.
