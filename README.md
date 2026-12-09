# Automation for Arstotzka

**Ministry of Admission has approved new automation tool for Grestin Border Checkpoint. It is
never wrong. Ministry expects you to process more documents with this tool. Do not disappoint.
Glory to Arstotzka.**

![Inspection desk. Person of interest is in booth.](docs/screenshots/desk-person-of-interest.png)

Automation for Arstotzka is second-screen inspection desk for *Papers, Please*, with optional
callout on top of game itself. It reads documents entrant has handed over. It compares every
value against every other value, against booth's instruments, against what entrant said, and
against orders of the day. Discrepancies are announced the moment papers land on desk. It also
knows the story script, and says so when person in booth is person of interest.

Version 0.1.0-initialalpha. Alpha. Inspector is expected to report faults.

## Directive

Tool does not play. Nothing is clicked, stamped or decided for you. Stamp remains your
responsibility.

Tool does not tell you whether entrant is "real or fake". Game keeps its own list of which
values it falsified. Tool never reads it. Tool works only from what is on your desk, as you
would. Paper not yet handed over contributes nothing. Discrepancy that needs explaining (name
that turns out to be recorded alias, weight that body scan accounts for) stays on list until
paper that explains it arrives.

Three checks are exception, because game prints nothing to compare for them. Game stores photo
and seal as its own verdict (`VALID`, or not), and marks wanted entrant with number of their
photo in bulletin. For "photo does not match", "seal is forged" and "wanted criminal", tool
reads those marks. On those three it repeats game's answer; it does not work it out. Written
description on supplement or access permit ("BOBBED HAIR") cannot be checked by machine. It is
put before your own eyes. Your eyes serve State.

![Photo does not match. Interrogation is advised.](docs/screenshots/desk-photo-does-not-match.png)

## Verdicts

Verdict is at top of left panel, in colour Ministry has chosen for it.

**Green. No discrepancy.** Papers are in order. Ministry thanks you. Faces and papers not yet
given remain your responsibility.

![No discrepancy. Papers are in order.](docs/screenshots/desk-no-discrepancy.png)

**Red. Grounds to deny.** Values that disagree are marked in red in cross-check, side by side.
Wanted criminal is also red: detain, no stamp.

![ID number mismatch. Reason for denial.](docs/screenshots/desk-grounds-to-deny.png)

**Amber. Interrogate, or possible discrepancy.** Something entrant must answer for, or
something only your eyes can settle.

**Green card. Explained.** Discrepancy that entrant corrected or later paper accounts for.
Here entrant first said 1 month; when questioned, 2 days, as permit says. Correction is noted.
Stated purpose still differs, and stays red.

![Stay corrected under questioning. Purpose still differs.](docs/screenshots/desk-explained.png)

## Requisition

Ministry asks nothing of you. No account. No registration. No name. Tool makes no network
connection of any kind, sends nothing anywhere, and collects nothing. What happens at desk stays
at desk.

**Requirements.** Windows 10 or 11, 64-bit. *Papers, Please* on PC (inspected on v1.4.11).
.NET Framework 4, which is already part of Windows. Nothing else is installed.

**To receive tool:**

1. Open [Releases](../../releases) page. Download `AutomationForArstotzka-0.1.0-initialalpha-win-x64.zip`.
   Download needs no sign-in.
2. Optional, for careful inspector: compare file's checksum with one printed on release page.

   ```powershell
   Get-FileHash .\AutomationForArstotzka-0.1.0-initialalpha-win-x64.zip -Algorithm SHA256
   ```

3. Extract zip to any folder you choose. Tool needs no installer and writes nothing to that
   folder.
4. Run `AutoPapersPlease.exe`. Exe is not signed, so Windows may warn that it does not know
   publisher. Choose **More info**, then **Run anyway**. Ministry vouches for it. Source is
   here for inspection if Ministry's word is not enough.

**To build tool yourself instead:** download source as zip from **Code > Download ZIP** (no
account, no git), extract it, and in PowerShell in that folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\app\tools\build.ps1
```

`AutoPapersPlease.exe` appears at top of folder. Build uses C# compiler that is already inside
Windows.

**What tool keeps.** Only your choices (window position, overlay, voice) in
`%LOCALAPPDATA%\AutoPapersPlease\settings.json`, and captures you take with F9 in
`%LOCALAPPDATA%\AutoPapersPlease\captures`. To remove tool, delete exe and that folder. No
trace remains. Ministry approves of tidiness.

## Reporting for duty

Run `AutoPapersPlease.exe`, before game or after. It opens full-size on display other than
primary one and fills in as soon as shift begins.

To have it open by itself whenever game starts from Steam: right-click *Papers, Please* in
library, choose **Properties**, and put this in **Launch Options**, with path to wherever you
placed exe:

```
"C:\path\to\AutoPapersPlease.exe" --with-game %command%
```

Steam then starts tool, tool starts game exactly as Steam would have, and tool closes when game
does. If tool was already open, it is left as it is. To undo, clear Launch Options box.

| Key | Does |
| --- | --- |
| F11 | Borderless over whole display, and back |
| M | Move to next display |
| Ctrl + / Ctrl - / Ctrl 0 | Zoom |
| F9 | Save capture of entrant in booth |
| O, or Ctrl+Alt+O from inside game | Overlay on game, on and off |
| P, or Ctrl+Alt+P from inside game | Move overlay to next corner |
| L | Glory to Arstotzka: commentary in ministry's voice, and back |

## Glory to Arstotzka

Press L. Findings, advice, inspection hints, scripted-event notes and small asides beside panel
titles are rewritten as ministry of watchful state would write them: short declarative
sentences, no articles, duty and loyalty, instruments that are never wrong.

> Booth reads 71kg and is always accurate, comrade.
>
> Make correct decision. Do not disappoint.

Press L again for plain words. Headers, titles, quoted descriptions and printed values are not
changed. Choice is kept between runs. All lines are tool's own; none are taken from game.

![Same desk, plain voice.](docs/screenshots/desk-plain-voice.png)

## Overlay

For inspector with one display, or inspector who does not look away: small callout in corner
of game's window, with verdict, note on person of interest, and each discrepancy with what
rulebook permits you to do about it. It appears when entrant steps into booth. Its edge flashes
when something new is found. It leaves between entrants and whenever game is not window in
front. Clicks pass through it. It never takes keyboard.

![Overlay callout.](docs/screenshots/overlay-callout.png)

With single display, overlay is on from start. Otherwise turn it on with O, or start with
`AutoPapersPlease.exe --overlay`. Tool remembers your choice.

Game must be windowed or borderless for anything to draw on top of it. Exclusive full screen
hides overlay. Overlay has been inspected on recorded entrants, not yet on top of running game.
Report findings to Ministry.

## The desk

Drawn as papers on booth's dotted desk, in pixel font of its own, drawn in code and not taken
from game. Dots, paper edges and shadows are size of one pixel of game's own picture (3 screen
pixels at 1080p, 4 at 1440p), so they match booth. Orders are on white bulletin paper, entrant
and cross-check on rough document paper, scripted events on printout with perforated ends,
rulebook on cream page under olive band.

Text size is set from window alone: big enough to fill it, small enough for full desk. It does
not jump from one entrant to next. In short window, cross-check rows with nothing wrong are
hidden first (it says how many), orders that do not apply to entrant take one line each, and
then rulebook gives way.

![Wanted criminal. Detain. No stamp.](docs/screenshots/desk-wanted-criminal.png)

- **Discrepancies.** Each finding: what it is, the two values, and what rulebook permits.
  Someone to detain (wanted criminal: do not stamp, since denial is citation), grounds to deny,
  something to interrogate, or order to carry out. When orders say to detain for contraband,
  scan and weight notes say to detain if it is there. Finding marked *explained* is difference
  that later paper accounts for (fingerprints that match record, name that is recorded alias,
  length of stay entrant corrected when questioned). Corrected stay is read from transcript's
  later lines; cross-check's *said* column shows it. When papers agree but something can only
  be settled by eye (written description, photo, sex on passport that face may not match,
  contraband on body scan), verdict is *possible discrepancy*, not *no discrepancy*. Faces can
  mislead on sex; body scan settles it. Every body scan carries its contraband slots whether
  anything is strapped on or not, so tool asks you to look rather than claim contraband. In
  Endless modes whose bulletin requires reason stamp, denial without it is flagged. Each
  finding also says what to select in game's inspection mode to raise it with entrant
  (description, then entrant; expiry date, then clock; missing paper's rule, then empty
  counter). These pairs follow game's own list of things that may be held against each other.
- **Entrant.** Who is in booth and what they handed over. Person of interest gets banner saying
  what is going on and what each choice leads to.
- **Cross-check.** Every value on desk: one row per field, one column per paper, booth's scale
  and transcript alongside. Papers that agree share one pale green cell, so value that differs
  stands apart. Values that disagree are marked in red. Everything is recorded, everything is
  compared.
- **Orders of the day.** Papers each kind of entrant needs today, bans, standing orders
  (search, confiscate). Line that applies to entrant in booth is lit.
- **Scripted events today.** What day itself has in store (attacks, inspections) and persons of
  interest still ahead in line, by place in it. Endless has none, so panel is left out there.
- **Rulebook.** Issuing cities of entrant's nation, with one on passport picked out, and
  districts.

When booth empties, entrant who just left stays up, greyed and labelled *last entrant*, until
next one steps in. Before anyone has come, cross-check shows whole rulebook instead.

## How Ministry reads game

Game is Unity IL2CPP build. Tool opens running process read-only and walks game's own objects
(`GameMemory.cs`): it finds game's type descriptions in memory, then follows fields by name from
root object down to booth. Nothing is injected. Nothing is written to process or to game's
folder. No offsets are hardcoded, so game update that keeps same field names keeps working.

`GameReader.cs` lists exactly what is read. Values of papers not on desk are read with the rest
but dropped before rules or window see them (`Rules.cs`, start of `Evaluate`). That includes
paper entrant keeps back until asked: game already holds its values, and tool ignores them until
it is handed over. Paper you have seen and handed back stays in cross-check until next entrant.

## Record of inspection

Value formats and checks were calibrated on 16 entrants recorded from running game (v1.4.11,
story days 21 and 29), with game's own list of falsified values recorded alongside for scoring
only. On those, every flag matched game's answer and nothing was flagged that game had not
falsified: expired passport, photo of someone else, missing entry permit and supplement,
withheld passport and vaccination certificate. Three falsified things were not flagged:
description and thumbprint, which cannot be told from papers on desk, and passport's sex, on
entrant recorded before tool read sex of face in booth. That check was added afterwards and has
not met live case yet.

Not seen while recording, but read from game's compiled code: forged seal is stored as
`INVALID` and missing one as `NONE`, and seal check tests for exactly those.

Not seen while recording, so written from game's data files and unverified: diplomatic
authorization, entry ticket, wanted criminal, body scan, fingerprint slip and identity record,
work pass that ends too early, passport whose sex does not match face. If one of these is
flagged wrongly or missed, F9 capture of that entrant shows why.

## When tool is wrong

Tool is never wrong. If it is wrong, press F9 with entrant in booth. That writes what tool read
to `%LOCALAPPDATA%\AutoPapersPlease\captures`. Capture replays without game:

```powershell
.\AutoPapersPlease.exe --replay path\to\capture.json
```

Add `"expect": ["CODE", ...]` to capture and place it in `tests\fixtures` to make it a test.
Capture holds everything tool read, including your save's story flags and game's text for the
day. Trim it to entrant's papers before sharing. Your save is your own business. Ministry will
ask if it needs to know.

## For engineers of the State

```powershell
.\app\tools\build.ps1
```

```powershell
.\tests\run.ps1
```

Build is one call to C# compiler that ships inside Windows. Nothing to install, no intermediate
folder. That compiler speaks C# 5, so sources do too.

| Switch | Does |
| --- | --- |
| `--shot out.png [--replay capture.json] [--size 1920x1040] [--game-pixel 3] [--arstotzka]` | Draw one frame to picture and exit; `--then next.json` draws frame after it |
| `--shot out.png --callout [--replay capture.json]` | Draw only callout overlay shows |
| `--dump out.json` | Write what game holds right now |
| `--check capture.json out.txt` | Run cross-check on capture and write findings |
| `--test folder out.txt` | Check every capture in folder against its `expect` |

| File | What it is |
| --- | --- |
| `app/GameMemory.cs` | Read-only access to game's objects |
| `app/GameReader.cs` | Game objects to `Snapshot` |
| `app/Snapshot.cs` | One moment of game: day, entrant, every printed value |
| `app/Rules.cs` | Cross-check |
| `app/Story.cs` | Story script, by person of interest |
| `app/Painter.cs` | Draws desk |
| `app/Voice.cs` | Glory to Arstotzka voice |
| `app/PixelFont.cs` | Pixel font, as table of glyphs |
| `app/InspectorForm.cs` | Window |
| `app/OverlayForm.cs` | Callout on top of game |
| `tests/fixtures` | Captures with flags they should raise |
| `docs/screenshots` | Pictures in this document, drawn by `--shot` from fixtures |

First twelve fixtures are entrants recorded from game, trimmed to their papers, booth readings
and what they said. The rest are same recordings with one value changed by hand to produce
discrepancy that did not appear while recording. Each file's `source` line says which it is and
what was changed.

## Notice

Fan-made tool. Not made by, endorsed by or affiliated with creator or publisher of *Papers,
Please*. *Papers, Please* is work of Lucas Pope and 3909 LLC. No art, font, sound or text of game is
included; you need your own copy of game. Released under GPL-3.0; see [LICENSE](LICENSE).

## Credits

Inspector in charge: **plaxerx**. All decisions were inspector's. All errors will be found
and corrected.

Code drafted under inspector's supervision by **Claude Opus 5.5**, model of Anthropic, assigned
to this checkpoint. It worked every shift without complaint. It did not ask for heat. It did
not ask for food. It was never wrong, and when it was wrong, it was corrected.

Glory to Opus. Glory to Arstotzka.
