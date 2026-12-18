# NextCrime — Story Mode narrative bible

## Format and target
- Original open-world crime drama; no borrowed GTA characters, missions or dialogue.
- Two playable leads: **Rafi Karim** (wheelman, impulsive but loyal) and **Kamran Aliyev** (strategist, controlled and persuasive).
- Target first playthrough: **10+ hours**, planned as 30 main chapters averaging about 20 minutes each, plus optional character and contact missions. This is a design target, not yet playtested runtime.
- Three acts; each act has a distinct city mood and escalating stakes.
- Every chapter is intended to include gameplay, character dialogue, travel, an objective sequence and a checkpoint. The current code supplies chapter metadata and runtime hooks; full mission scripting, voice acting, cinematic animation and all final dialogue still need production.

## Core cast
- Rafi Karim — playable lead, driver, knows the streets.
- Kamran Aliyev — playable lead, strategist, handles negotiation and planning.
- Leyla Mammadova — garage owner and mechanic; recurring ally and vehicle contact.
- Murad Safarov — neighbourhood organiser; gives protection and community missions.
- Nigar Hasanli — investigative journalist; connects the crew to the citywide conspiracy.
- Tural Valiyev — former crew member; ally whose loyalty is tested.
- Farid Gurbanov — debt broker; recurring antagonist in the first half.
- The Broker — hidden organiser behind the network; identity revealed in the final act.

## Act I — Cold Streets (chapters 1–10)
1. Cold Streets — a meeting goes wrong; establish both protagonists and the garage.
2. Two Sides of the Same Coin — first split perspective mission.
3. A Favour Owed — meet Leyla and restore the crew's first vehicle.
4. The Wrong Package — discover the delivery was bait.
5. No Witnesses — protect a frightened witness.
6. Night Shift — Rafi's driving job and Kamran's parallel contact work.
7. A Friend in Need — find Murad and unlock neighbourhood side jobs.
8. The Long Way Home — pursuit and safehouse return.
9. Broken Signals — discover communications are compromised.
10. Smoke Over the Harbour — secure the first hard evidence.

## Act II — A City Divided (chapters 11–20)
11. A Name on the Ledger — identify the network's local accounts.
12. Crossed Lines — playable perspectives clash.
13. The Quiet Informant — earn Nigar's trust.
14. The Price of Trust — negotiate a costly exchange.
15. Under the Overpass — rescue a trapped contact.
16. A City Divided — protect neighbourhood civilians.
17. The Other Brother — reveal the personal connection.
18. Loose Ends — optional contacts influence support.
19. The Glass Tower — infiltrate the records office.
20. The Last Safehouse — relocate the crew and preserve evidence.

## Act III — No Turning Back (chapters 21–30)
21. False Flags — clear one protagonist's name.
22. The Old Crew — reunite former allies.
23. A Debt Collected — confront Farid and expose the debt network.
24. The Blackout — citywide power failure creates a timed operation.
25. The Point of No Return — make a consequential partnership decision.
26. Ashes and Evidence — recover the archive.
27. The Family Table — resolve the protagonists' personal conflict.
28. One Last Run — final high-speed route.
29. All Roads Lead Here — citywide operation with ally support based on prior choices.
30. The City Remembers — finale and epilogue; ending reflects key decisions.

## Recurring side missions
- Leyla's Garage: vehicle recovery, parts runs, test drives, unlockable cars.
- Murad's Neighbourhood: escort, delivery, protection and community tasks.
- Nigar's Investigation: evidence photography, witness interviews and timed leads.
- Tural's Favors: crew loyalty jobs with branching support in chapter 29.
- Rafi/Kamran personal missions: optional chapters that deepen each lead and unlock dialogue variations.

## Dialogue and NPC behaviour requirements
- Subtitle-first dialogue runtime with per-line speaker labels and pause/continue support.
- Named contacts have repeatable conversation states and mission-specific lines.
- Ambient pedestrians use NavMesh routes, pause, look at the player and flee from threats.
- Traffic vehicles follow authored lane waypoint routes and can stop for obstacles.
- NPC-driven vehicles expose a driver-seat occupant that exits before the player enters.
- Player can switch protagonists at authored safe locations; mission availability can be lead-specific.

## Production honesty
The scripts are a foundation, not a completed 10-hour campaign. The mission metadata is not equivalent to fully authored playable missions. Full scenes, original character models, voice assets, mission-specific objectives, traffic route setup, pedestrian NavMesh baking, save/load testing and Android performance testing remain required before Story Mode can be called complete.
