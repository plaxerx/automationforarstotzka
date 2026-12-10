# Automation for Arstotzka

**Ministry of Admission has approved new automation tool for Grestin Border Checkpoint. It is
never wrong. Ministry expects you to process more documents with this tool. Do not disappoint.
Glory to Arstotzka.**

![Inspection desk. Person of interest is in booth.](docs/screenshots/desk-person-of-interest.png)

Automation for Arstotzka is second-screen inspection desk for *Papers, Please* for make benefit
of our comrade immigration officer. It automatically reads documents entrant hands over and never
makes mistakes. If any mistake is found, it will be corrected. Officer is expected to report
faults.

## Directive

![Photo does not match. Interrogation is advised.](docs/screenshots/desk-photo-does-not-match.png)

## Verdicts

Verdict is at top of left panel, it is never wrong.

**Green. No discrepancy.** Papers are in order. Ministry thanks you. Check faces for discrepancy.

![No discrepancy. Papers are in order.](docs/screenshots/desk-no-discrepancy.png)

**Red. Grounds to deny.** Values that disagree are marked in red in cross-check. Wanted criminals
are also red. Detain on behalf of the state.

![ID number mismatch. Reason for denial.](docs/screenshots/desk-grounds-to-deny.png)

**Amber. Interrogate, or possible discrepancy.** Something entrant must answer for, or
something immigration officers must use their judgement to verify. Do not disappoint.

**Green card. Explained.** Discrepancy that entrant corrected or later paper accounts for.
Correction is noted. Ministry thanks you.

![Stay corrected under questioning. Purpose still differs.](docs/screenshots/desk-explained.png)

**Requirements.** 

Windows 10 or 11, 64-bit.
*Papers, Please* on PC (inspected on v1.4.11).
.NET Framework 4.

## Reporting for duty

Run `AutoPapersPlease.exe`, before game or after. Currently unsigned. Scan for dissidents.

Ministry can have it open by itself when game opens from Steam:

right-click *Papers, Please* in Steam library, choose **Properties**, and put this in 
**Launch Options**, with path to wherever you placed exe:

```
"C:\path\to\AutoPapersPlease.exe" --with-game %command%
```

## Glory to Arstotzka

Press L for more lore friendly language.

## How Ministry reads game

Game is Unity IL2CPP build. Tool opens running process read-only and walks game's own objects
(`GameMemory.cs`): it finds game's type descriptions in memory, then follows fields by name from
root object down to booth. Nothing is injected. Nothing is written to process or to game's
folder. No offsets are hardcoded, so game update that keeps same field names keeps working.

`GameReader.cs` lists exactly what is read. Values of papers not on desk are read with the rest
but dropped before rules or window see them (`Rules.cs`, start of `Evaluate`). That includes
paper entrant keeps back until asked: game already holds its values, and tool ignores them until
it is handed over. Paper you have seen and handed back stays in cross-check until next entrant.

## When tool is wrong

Tool is never wrong. Submit to Ministry for bug correction.

## Notice

Fan-made tool. Not made by, endorsed by or affiliated with creator or publisher of *Papers,
Please*. *Papers, Please* is work of Lucas Pope and 3909 LLC. No art, font, sound or text of game is
included; you need your own copy of game. Released under GPL-3.0; see [LICENSE](LICENSE).

## Credits

Minister in charge: **plaxerx**. All decisions were minister's. All errors will be found
and corrected.

Code drafted under ministers's supervision by **Claude Opus 5.5**, model of Anthropic, assigned
to this checkpoint. It worked every shift without complaint. It did not ask for heat. It did
not ask for food. It was never wrong, and when it was wrong, it was corrected.

Glory to Opus. Glory to Arstotzka.
