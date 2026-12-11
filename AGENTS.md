# Pathing Plus — repository instructions

This repository is one Slay the Spire 2 mod. These instructions apply throughout it.
A more specific `AGENTS.md` may add to or override them for its directory.

`docs/sts2-modding.md` describes how the game's mod loader, manifest, and Steam Workshop
pipeline work. Those are platform facts. This file is how I want the work done.

## This mod

| | |
| --- | --- |
| Mod id | `PathingPlus` |
| Display name | Pathing Plus |
| Installs to | `<game>/mods/PathingPlus/` |
| Manifest | `PathingPlus.json` |
| Version is also printed in | `PathingPlusCode/MainFile.cs` (`Version`, shown in the in-game byline under the settings gear) |
| Gameplay | Informational only; `affects_gameplay` is `false` |
| Dependencies | None yet |

The mod adds route planning to the map screen. Clicking a non-travelable map node pins
it as a waypoint — double-clicking pins every pinnable node of that kind at once, and
toggles off when the rest of the kind is already pinned (the double-click's own first
click flips the clicked node, so the rule judges by the others). The mod enumerates
every route from the current position through all pins and draws them as runs of the
game's `map_dot` texture (native jitter, flips, and rotation noise, seeded per route;
girth and spacing are sliders, and default to native girth at a tighter 10px pitch) in
its own overlay layer inside `TheMap` (above the game's dotted connections, below the
node icons). Colors come from `StsColors`; the >threshold union view is darkBlue at
0.65 alpha — it is the entire display at act start, so it must not be faint. With a page's worth of routes or fewer left (five unless **Routes per Page** says
otherwise, up to ten), a legend panel above the native Share
button shows them as a table — one row per route, headed by a dash in the route's own
line color (or a pin once it is locked), sorted most elites first then most fires, count columns
headed by map icons in the fixed order
elites / fires / combats / shops / chests / events, zeros dimmed — plus a vertical
icon-column tooltip (boss end at the top) on hover/focus, darkening that route to
the traveled-ink color on the map while the rest fade. Pinned nodes are stamped with
the game's own map_circle art tinted rust — always `map_circle_4`, the completed
frame: the earlier four are the drawing animation and look torn as stills. The
controller cursor is the same art in gold, shown only while
`NControllerManager.IsUsingDirectionalNavigation` — and taken down by the mouse's own
first event, since nothing announces the switch away from a controller: the focus
events that place the ring simply stop arriving, leaving it stranded on the map.

Overlay stacking is tree order only — **never `ZIndex`**: a nonzero ZIndex is
canvas-global and draws over screens the game layers above the map (a z-10 route
highlight once cut a black line across the deck screen). The overlay keeps dot, pin,
and cursor sub-layers, and highlight prominence is a `MoveChild` within the dot
sub-layer.

Two lifecycle rules the hard way: the map screen's root stays in the tree when the
map closes (the game only hides its own contents), so every panel parented to the
screen root hides itself on `Closed` and shows on open — or it lingers over combat
and the settings menu. And a locked route is matched by suffix, not equality:
advancing a floor along it shortens every recomputed route by its head, so the tail
IS the same plan; deviation clears it naturally because the new position is no
longer on the stored route.

`MapToolbar` is the mod's corner of the screen: one tray holding the help badge, the
settings gear, the view button, and the byline, with the slot geometry as constants
the other three read. Its face is the Compendium's own card panel
(`common_ui/submenu_panel_short.png`, portrait art) built at swapped dimensions and
turned 90° — rotation about the top-left corner sends local (x, y) to (−y, x), so the
node starts at the tray's right edge for the turned rectangle to land on the tray.
The view button wears the pause menu's face (`reward_screen/reward_item_button.png`
plus the `hsv` shader at s 0.8 / v 0.9) and its lettering, and **names the next
action rather than the current state**: Zoom Out → Rotate → Zoom In. The byline is
pale lettering over a dark outline and a light drop shadow rather than dark ink on the
parchment — the panel's grain eats dark text at that size. It carries the **name and
version only**; the author is said once, properly, in the help panel.

The settings panel hangs directly beneath the toolbar on the same right edge, wearing
the same card art upright, and any click outside it dismisses it (a full-rect catcher
added before the panel, alive only while it is open). Its height follows
`_rows.GetCombinedMinimumSize()`, so folding a section away takes the parchment with
it. Its scroll container keeps the rows reachable when the screen limits its height,
and follows controller focus. Path Mode and Path Markers are
pull-downs built here (`AddDropdown<T>`, any enum)
rather than the native `settings_dropdown` scene, whose root is scriptless — its
behaviour lives in the settings screen, so it cannot be instantiated as a control.
Everything but those two lives under a collapsible **Advanced** heading.

`HelpTip` is the **?** badge left of the gear: the map's own hand-inked circle
(`map_circle_4`) with a "?" over it, showing a parchment panel of instructions on
hover, pinned open by a click. It exists because the mod puts a new tool in the game's
own tray and quietly widens what two of the existing ones do — the eraser, and Clear
Drawings — so nothing on screen would otherwise say so. **Its prose lives in
`text/<language>/help.txt`, not in the C#** — player-facing text is David's to edit, and should
never need a code change or a JSON escape to reword. It is an `EmbeddedResource`, so
there is no loose file to package and no way for the two to disagree; `#` lines are
comments and the lines within a paragraph are joined, so the file can be hard-wrapped
for editing without every wrap becoming a line break on screen. The title above it
(name, version, author) stays generated from the manifest — a version typed into a
text file goes stale. The same rule covers `text/description.txt` (the in-game mod
list; a build target copies it into `PathingPlus.json`) and
`workshop/workshop-description.txt` (the Workshop page; `package-workshop.ps1` copies
it into `workshop.json`). Both syncs are one-way and never fail the build — the `.txt`
wins, so never hand-edit those JSON fields.

**Every label the mod draws is translated** (`ModText`, Simplified and Traditional
Chinese so far). Short strings live in `text/<language>/strings.txt` as `key = value`,
the help panel in `text/<language>/help.txt`, one folder per game language code
(`LocManager.Language`), embedded as `<lang>/<file>`. Never put a player-facing literal in
the C#: add a key to `text/eng/strings.txt` and every translation, or the
`TextFilesTests` key-parity test fails. Lookups fall back to English key by key. Three
things to keep:

- **The language is read at the point of use, not cached.** The game only changes
  language from the main menu, so every map screen is built in one language, but the
  Settings → Input row (`PathToolHotkey.EnsureTitle`) is built on the very screen the
  change is made from.
- **Punctuation belongs to the translation.** The colon in a slider row
  (`settings.value`) and the brackets around a shortcut (`tool.title_with_key`) are part
  of the string, because Chinese writes them full-width as the game does.
- **Fonts take care of themselves, as long as labels stay `MegaLabel`s** with their font
  set before they enter the tree: `MegaLabel._Ready` swaps in the game's own CJK face
  (`FontManager`) over whatever override it finds. A plain `Label` would render CJK with
  whatever fallback Godot finds, or not at all.

Shared terms come from the game's own `localization/<lang>/*.json` (extract them from the
`.pck`); zht is a Taiwan-style translation of its own, not converted zhs. The manifest
`description` and the Workshop page are English only — neither has a per-language form
the mod can fill.

Two things about that panel are load-bearing. Its text is laid out **absolutely, not
in a container**: an autowrapping `Label` reports a near-zero minimum width, so inside
a `VBoxContainer` it collapses to one word per line. And body text gets a **drop
shadow, never an outline** — `outline_size` traces every glyph on all sides, which at
17px closes the counters and thickens the strokes until a paragraph reads as a grey
mass. The card art is modulated to ~40% brightness underneath, because pale lettering
only separates once the parchment stops competing for the light end of the range.

`AutoPathMenu` is the pull-down on the toolbar's second row: pick Max Elites / Fires /
Shops / Events / Combats and every complete route is scored by that legend row, the
best up to a page's worth (**Routes per Page**) replacing the plan outright. It wears the pause-menu button face
because a bare label is nearly invisible when focused — there is nothing to light up
but the text. Treasure is not offered: an act carries one, so maximising it is not a
choice. Selecting every node of several routes also selects pairs those routes never step
between, and the edge model would draw them as extra routes nobody asked for, so
`ApplyAutoPath` **cuts every step no chosen route uses**. That is what makes "the best
five" mean five.

**The toolbar is reachable with a gamepad.** `WireToolbarFocus` chains help ↔ gear ↔
zoom across the button row, down to Auto-Path, and on into the legend, with
`RouteLegendPanel.SetTopNeighbor` closing the loop upward. Two rules keep it working.
Focus neighbour paths must be computed **from the control that carries the property**,
never from a parent — a path measured from the legend panel resolves one level short
and Godot rejects it outright (`Neighbor focus node path is invalid`). And every
control that acts on `select` must call `AcceptEvent()`, or the same press travels on
to the map and moves the player a node; for the same reason `NodeNavigator.SetActive`
takes `takeFocus: false` while the toolbar holds focus.

**The right stick scrolls the map** (`RightStickScrollPatch`), the arrangement the
first game used: left stick and d-pad for selection, right for the view. It nudges
`_targetDragPos` in a prefix on `NMapScreen._Process`, so the screen's own easing and
its rubber-band clamp back into [-600, 1800] still apply; writing the container
position would fight both. Suspended while zoomed out, where the whole act is on
screen already.

**Beware `NMapDrawingInput.Create`.** It picks its implementation from
`IsUsingDirectionalNavigation` **at the moment of creation** and never revisits it, so
a quill picked up with the mouse stays a `NMouseModeMapDrawingInput` — one that
follows the pointer and never asks the left stick anything, which looks exactly like a
broken stick. `SyncToolToInput` rebuilds the tool when the device changes, keeping
mode and cursor position.

**Path drawing is a tool, not a mode the mod is permanently in.** `PathToolButton`
adds a fourth icon to the game's own drawing tray — quill, eraser, Clear, path — and
selecting it is what makes a stroke plan a route. Underneath it is plain
`DrawingMode.Drawing` plus one flag (`PathingView.PathMode`): the cursor, the stroke
plumbing and all three input drivers stay native, and only what happens to each point
differs. That is why the flag has to be set **last**, after `SetDrawingModeLocal`,
and why `MapDrawingModePatch` watches every mode change — stopping the old tool runs
`SetDrawingModeLocal(None)`, which puts the path tool down again.

Three rules keep the flag honest. Only **one icon is lit**: path mode is Drawing
underneath, so `UpdateDrawingButtonStates` would light the quill too, and the postfix
turns it back off (`SyncToolButtons`). A mouse stroke's pen is **armed, not set** —
the press decides it before the tool exists, and the game refuses to start a stroke
while input is disabled or the act animation runs, so arming leaves a note that the
tool collects (`ArmPathStroke` / `TakeArmedPen`) rather than lighting a toolbar over
an empty hand. And `SyncToolToInput` **re-reads the flag before rebuilding**, because
a change of device is not a change of pen.

**The path tool has a rebindable key, default Q.** `PathToolHotkey` joins the game's
own input system rather than watching for a key itself: the game drives shortcuts
through `NInputManager`'s action → key dictionaries, not Godot's input map, and
Settings → Input is built from lists of remappable actions that edit those same
dictionaries. So the action is registered with Godot carrying no key event of its own,
its default is written into `DefaultHotkeyInputMap` (the base every saved mapping is
layered onto, and exactly what Reset to Default restores), and it is added to
`remappableMKbInputs` — the list the settings screen builds rows from — and
`remappableKbOnlyInputs`.

Three things about that are load-bearing. **The default is mouse-and-keyboard only**:
keyboard-only mode is a separate map where Q is already the deck, and a default there
would open two things at once. **It is deliberately absent from
`remappableControllerInputs`**, because rebinding a controller button hands the button's
previous owner the button the rebound action used to have, and an action that starts
with none has nothing to hand over — controller players already reach the tool with the
left stick. And **a row must be able to name itself before it tries to**:
`NInputSettingsEntry._Ready` reads its title through `commandToLocTitle` into the
`settings_ui` loc table with no tolerance for a missing key, and a row that dies partway
through `_Ready` leaves signals it never connected to be disconnected on the way out —
a broken Settings panel for the game's own bindings, not merely a missing row.

**The defaults patch can lose a startup race, so the game's merge is redone after it.**
`NInputManager` builds its key maps as soon as Steam Input has initialised, but the mod
loader first awaits a Steam Workshop query and only then runs mod initializers. When the
input manager wins (it does on 0.114), the maps are built from unpatched defaults and Q
is simply not bound — no error, nothing. So `Install` ends with
`InputDefaultsPatch.MergeIntoLiveMaps`, which reads the (now patched) default tables and
adds every action the live maps lack — the game's own defaults-then-saved merge, run
again. It names no key: a rebinding is always present (the game saves the whole map on
any rebind) and so is never touched. It holds a default back when another action already
has that key, since a player may have given it away while the shortcut was missing. An
empty live map means the manager has not loaded yet and will read the patched table
itself.

**A rebind must not assume the action has a key.** The game's rebind swaps keys, reading
the rebound action's old key with `map[input]` and no check, so an action with no entry —
the shortcut in the keyboard-only map, which has no default on purpose — threw there and
left Settings → Input stuck listening. Prefixes on `ModifyMKbKey` / `ModifyKbOnlyKey` seed
`Key.None` for a missing action first, so the key's previous holder becomes unbound
instead (taking E unbinds End Turn and Confirm together: the game keeps them on one key).
The game matches keycodes against every entry with no check for None, which vanilla
never needed, so prefixes on `ProcessHotkeyInput` / `ProcessFkbInput` drop key events
that carry no keycode — they match nothing in a vanilla map.

`ModStrings` is what makes that possible: **`LocTable.MergeWith` is public**, so a mod
can add loc entries and then use any native widget that takes a `LocString` — the
settings row title and the toolbar hover tip both do. Entries do **not** survive a
language change (`LocManager` replaces its whole table dictionary), so every caller
re-asserts them at the point of use — a prefix on `NInputSettingsEntry._Ready` for the
row, and per-show for the tip — rather than once at startup. Startup could not do it
anyway: **the loader runs mod initializers before `LocManager.Initialize()`**, so
`LocManager.Instance` is still null there. `ModStrings.Ensure` answers false quietly in
that window; writing to it from `Install` put a `NullReferenceException` in every
player's log on every launch (reported from the Workshop in v1.7.0).

The shortcut is live only while the map is (`ListenForHotkey` on open and close).
The binding is owned by the `NMapScreen`, and push and remove must both name it: from
0.114 the manager fires a binding only while its owner is visible and not behind an
open screen, and removes it only for the owner it was pushed with. On 0.111
`NHotkeyManager`'s blocking-screen mechanism only covers `MegaInput.AllInputs`, so a mod
action would still arrive from under a pause menu; the handler asks
`ActiveScreenContext.IsCurrent` for the same reason the mod's other hotkeys do.

**The drawing trail** (`PathingOptions.DrawingTrail`, on by default) answers a problem
the design creates: the mod's stroke is invisible on purpose — the native line is
suppressed so the route can be the drawing — which reads as a dead pen until the first
node is caught. `PathOverlay.AddTrailSegment` lays the game's **own drawing line**
(`scenes/screens/map/map_line_draw`, so width, round caps and joints, the trail texture
and the drawing shader all come free) under the pen in the character's own
`MapDrawingColor`, fading to nothing and **drifting onto the nearest map step** as it
goes: the ink says the stroke registered, and spends its second saying that a stroke is
really a run of lines between nodes.

**It is built in short polylines, not a node per sample.** That line tiles a texture
along its own length, so a node per sample restarts the texture — and puts two round
caps — every few pixels, which is exactly what makes a trail read as beads rather than
a stroke. Points are appended to one live line for `TrailChunkMs`, then a new one starts
**from the last point of the old one** so the two meet with no seam. Each line begins
fading when it is *created*, not when it stops growing: that is what gives the trail
per-point ages, and what stops a pen that pauses mid-stroke leaving one length hanging
at full opacity. `TrailChunkMs` is therefore a **share of the fade**, not a fixed span —
it is how far apart neighbouring lines are in their fade and how far a line has already
bent when its last points arrive, and a tenth of a second is right at a one-second fade
and wrong at a quarter-second one.

**Every point bends to its own target.** Sliding a whole line by one offset was the
first attempt and it was quietly wrong: one sample's measurement decided the drift for
a whole chunk of ink, so `TrailSnapRadius` governed the result only loosely and moving
the slider did little — which is exactly how it was reported. A `TweenMethod` walks a
0→1 factor and each point is interpolated to the step nearest *it*, so the range means
what it says, and the trail deforms onto the map's lines rather than sliding across
them. It also removes the old need to append in local space, since the line itself no
longer moves.

Two more things it would be easy to get wrong. Points are spaced **by distance
travelled**, not per event — the funnel fires once per motion event, so a slow stroke
and a fast flick would otherwise leave wildly different amounts of ink and a still pen
would pile them up. And the target is the point itself, rather than a distant line,
when nothing is within `TrailSnapRadius`: ink flying across open parchment claims a
connection the stroke is not making. Everything about the feel — fade, width, step,
whether it snaps at all, the snap range, and the pen's own `SnapRadius` — is a slider
under **Advanced**.

**The trail snaps to the whole map graph, not to the routes still open.** `MapSegments`
walks every node's successors. Taking the set from the surviving complete routes was the
first attempt, and it left the ink refusing to snap to lines the player could plainly
see: the map goes on drawing the steps behind the marker and the legs into the boss long
after no complete route runs through them.

**The quill is the game's quill and the eraser belongs to both.** Once planning has
its own tool the quill goes back to ink, so the
`UpdateCurrentLinePositionLocal` prefix stands aside for it. The eraser does not:
rubbing out is one gesture, and a player who has drawn ink and planned a route on the
same map means whichever is under the cursor — so the prefix cuts the plan and then
returns true so the game erases its own ink as well. That holds whatever the settings
say.

**A stroke takes one node per floor, and it is the one it came nearest.** A route takes
a single node from each floor, so a stroke should too. Passing within the pen's reach of
a node is not the same as meaning it, and with a generous `SnapRadius` a crowded floor
gave up two or three at once — forking the plan with nodes the line was never really
near, which is what "vestigial nodes" looked like. `_strokeFloors` holds the pick and
its closest approach per floor; coming **nearer** to another node on that floor later
*replaces* the pick rather than adding to it, so a stroke that starts ambiguously and
then commits still ends up saying one thing. Two limits keep this from becoming a rule
about pins in general: it is the **closest approach** that is tracked, not first contact
— otherwise drawing straight through a node and on toward the next floor lets a distant
neighbour steal it — and **only this stroke's own picks are ever displaced**, because a
pin already on the map was put there deliberately and same-floor pins are meaningful.
The record empties when the stroke ends, so a second pass may disagree with the first;
that is how a mistake gets corrected.

**The eraser works on steps, not nodes**: over the middle of a run it puts
that one (from, to) into `_cut`, and over a node (judged by the node's own rect) it
deselects the node and forgets every cut touching it. That is the whole reason the
plan is kept as edges — rubbing out one link between two nodes has to leave both
nodes, and their other links, exactly as they were. Drawing from one node onto the
next restores a cut step between *that pair only*; `_lastDrawn` tracks it and is
cleared when the stroke ends (`MapDrawingStopPatch`), or a later stroke starting
elsewhere would restore a link nobody drew over.

**Erasing the last line to a node takes the node with it.** Cutting steps rather than
nodes leaves a node selected with nothing joined to it, which draws as a pin sitting on
an empty floor with no explanation. So after a cut, the two ends of *that step* are
checked, and one left with no segment at all is deselected (with its own cuts). Two
things scope it deliberately. It is **only after a cut**, and only **those two ends** —
a pin with no lines is otherwise a perfectly good thing to be, since it is what every
plan's first click looks like, and a rule against unconnected pins would delete it. And
it needs **no cascade**: a stranded node contributes no segments, so dropping it cannot
strand anything else (`A_node_with_no_steps_left_is_holding_up_no_other_step` pins that
down, because the single-pass version is only correct while it holds). Erasing a *node*
does not trigger it, which is the one gap: that can strand a neighbour the same way.

**A cut lives only while both its ends are selected.** Deselecting either end forgets
it, and selecting a node clears every cut at that node. A cut outliving its context is
invisible state of exactly the kind the old node blocks were — two adjacent nodes
selected, no line between them, nothing on screen to say why — and it is the one way
this model can still surprise. Keep the invariant.

**A plan one floor short of the end is finished for the player.** `WithLastStep` adds
an act end node once some selected node is a direct predecessor of it. They stay out
of `_pins`, so they are never persisted and the eraser has nothing of its own to lift.

**Settings** (`PathingOptions` + `OptionsPanel`, a gear in the toolbar) persist to
`PathingPlus.settings.json` in the game's user data dir and raise `Changed`, which
redraws the open map. **Right-Drag Draws Paths** (on by default) is the only setting
that changes how the mod plans, and it covers exactly one thing: right-drag is the game's
shortcut for the quill, and with this on it picks up the path tool instead. Middle-drag
is the eraser either way, since the eraser already means both. It was called *Override
Drawing Controls* and did far more — it made the quill and the eraser plan routes, for
want of a tool of their own.

Suppressing that funnel is **not enough on its own** to keep native ink off the map.
`BeginLine` creates the `Line2D` and seeds it with two points half a pixel apart,
which round-capped in the character's drawing colour renders as a dot — so with every
later point dropped, that seed became the only thing drawn: one blob per stroke.

**The line must still be created.** `IsDrawing` is defined as
`currentlyDrawingLine != null`, and every input driver — `NMouseModeMapDrawingInput`,
`NMouseHeldMapDrawingInput`, `NControllerMapDrawingInput` — forwards motion only while
`IsLocalDrawing()`. Refusing to begin the line does not suppress a stroke, it
suppresses every *point* of it, and Drawing mode stops working altogether; that was
tried and it broke the mode outright. So the line is begun as usual and hidden:
`MapDrawingBeginPatch` raises a flag around `BeginLineLocal` and
`MapDrawingCreateLinePatch` sets `Visible = false` on the `Line2D` that comes back.
The flag is what scopes it to the local player — `CreateLineForPlayer` also runs for
lines arriving from other players, and theirs should still show.

Only the **path tool's** strokes are hidden: `MapDrawingBeginPatch` reads the override
mode it is handed (`__1`) rather than the drawings' own, because the override is not
written onto the drawing state until inside the very call it runs ahead of. The quill's
ink shows, and the eraser needs its line most of all — that line is what does the
erasing. With the path tool the `UpdateCurrentLinePositionLocal` prefix then **always**
skips the original, so the hidden line never gains a point.

Use the **point the patch is handed** — it is the controller's cursor as much as the
mouse — but converting it back is a trap worth knowing. The game produces it with
`Transform2D.Inverse()`, which Godot only defines for an **orthonormal** basis:
rotation is fine, scale is not. Vanilla never scales the map so their conversion
holds, but the zoom does, and their point then means nothing literal. Undo *their*
matrix with `AffineInverse()` to recover the true global point, then map-local via
`TheMap.GetGlobalTransform().AffineInverse()`. `Control.GetLocalMousePosition()` is
no use either: it is a plain translation that ignores rotation and scale.

In both, `PathSolver.ConnectSelected` replaces route enumeration entirely, and it does
**no pathfinding at all**: the plan is one segment per map step whose two ends are
both selected, less anything in `_cut`. The player's own position counts as selected,
so the first step needs no selecting. Selecting two nodes the map does not join draws
nothing, and a gap in the selection stays a gap.

Its predecessor, `ConnectWaypoints`, bridged selected nodes with *shortest* paths and
fell back to ever-earlier floors when a link was cut. That is the trap to remember:
**in a layered map every route between two rows is the same length**, one edge per
row, so "shortest" discriminates nothing and asking for the shortest paths between two
floors returns *every* path between them. A fallback from a distant floor therefore
drew a whole fan of line at once, and erasing one step could summon a sweep of route
across the far side of the map. `ConnectWaypoints` and `ShortestPaths` are gone; do
not reintroduce shortest-path bridging here.

`AssembleRoutes` then stitches those steps back into whole
routes, because the legend counts what a **path** holds, not what each link holds —
a plan that forks yields one route per branch. **Every assembled route is drawn**; the
legend's page is ranked by elites, then fires, then shops, and only those get a
colour and a column, the rest going down first as a faint backdrop. Cutting the extras
instead would answer the player's own drawing with silence.

**Only complete routes are tabulated.** A route earns a colour and a column only if it
ends where the act ends — the terminal nodes of the full enumerated routes, the boss
already trimmed off. A half-drawn path is a plan in progress, and putting it in the
table invites a comparison that means nothing: of course the short one has fewer
elites. Incomplete routes still draw, as backdrop, so a path does not vanish while it
is being made — which is why `UpdateOverlay` clears only when the backdrop is empty
too, not merely when nothing is shown.

Two earlier rules were wrong here and must not come back. Judging by "first waypoint
reached" admits any detour that dodges every intermediate pin — up an edge column
and back — because such a path is the *only* member of its pair and so survives even
a shortest-per-pair filter; that is what made the map's outer columns light up.
Requiring one route through every pin drew nothing at all as soon as two pins sat on
rival branches. Two earlier attempts were wrong and should not be
reinstated: best-match scoring made a second pin *widen* the picture by re-admitting
routes that skipped the first, and requiring every pin on one route drew **nothing**
the moment two pins sat on different branches. Pinnability is still computed from the
full routes, so every node ahead stays reachable. **Path Markers** picks the pin ring:
**Path markers have no setting** — they are small, and **transient**: they fade in when
the plan changes, hold three seconds, then fade out, and hovering a pinned node brings
them back (asking where the plan goes should not require changing it). Once transient,
none of *off* / *small* / *regular* was worth choosing between, so the option went.
A ring
that stays put reads as "somewhere I have been", which is the wrong thing to see on a
node ahead at the moment of choosing where to move; as feedback while drawing it is
exactly right. `ShowPins` is therefore told *whether the plan changed*: a redraw for
travelling, zooming, or reopening the map must not restart the timer, or the markers
come back at precisely the wrong moment. Sliders expose the dash
geometry (`DashWidth`, `DashLength`, `DashLengthVariance`, `DashSpacing`,
`RouteSeparation`) and the landscape framing (`LandscapeFit`, `LandscapeZoom`,
`LandscapeShiftX/Y`, re-fitted live through `MapZoom.Reapply`) for live tuning. The
saved file's fields are all nullable and applied only when present, so an older file
never zeroes a newly added option; **Reset to defaults** exists because a saved file
otherwise masks any default that moves in a later version.

Pins and the locked route persist across map opens and game restarts via
`PinStore` — one JSON file (`PathingPlus.pins.json` in the game's user data dir)
keyed by a SHA-256 of the map graph, so state only ever restores onto the exact map
it was made on. The **Zoom** button (upper right) scales `TheMap` around a pivot on
the screen's horizontal centre line so the native scroll code (which only writes
X = 0) cannot shove the view sideways; zooming back in snaps to the current row
using the native formula. While zoomed, all native scrolling is suspended — the
controller handler and the screen's own `_GuiInput` (drag, wheel, and with it quill
drawing starts) — because the whole map is on screen and movement is pure noise;
this is also what lets plan-mode controller navigation work without the view
fighting it.

**Pins use best-match scoring** (`PathSolver.MatchByPins`): routes are ranked by how
many pins they visit. The best tier always shows in full — ALL when a route hits
every pin, best-achievable coverage when pins conflict, never an empty result — and
lower tiers (at most two below the best, never zero-hit routes) are appended one
whole tier at a time while they fit the legend. Legend rows carry the score
("Route 1 — 6/7"). Same-floor pins are meaningful and allowed. The native Clear
drawings button clears the pins too.

**The map reopens in the view it was left in.** Every press of the Zoom button records
its result in `PathingOptions.LastView`, and `MapZoom.ShowRememberedView` puts that view
back on the way in — a player who reads the act in the wide view is otherwise zooming
out again every single turn. **Start in Wide View** (`PathingOptions.StartWide`, off by
default) survives as the memory's **starting value** and nothing more: its setter is
what writes `LastView`, which is also what makes turning it on mid-run mean the *next*
open rather than the next launch. `LastView` is deliberately never written to the
settings file — a view is where the session got to, not a preference, and persisting it
would leave that setting meaning nothing at all after the first press of the button.
`Reset` and `ResetOutOfSight` put the map upright without touching it: tidying up after
the mod is not the player choosing a view.

`ShowRememberedView` must run **after** the first `Refresh` and never in place of
`Reset`: `Apply` drops back to the normal view when `_nodeCenters()` is empty, and it
is empty until a refresh has read the point dictionary. It is deferred a frame on top
of that, because the node rects it frames against are only final after a layout pass.
It snaps rather than tweens — animating on open shows the normal map and then flips
it, which reads as a glitch. `Toggled` therefore carries an
**instant** flag: the node icons counter-rotate in step with the map, and snapping the
map while they tween leaves every icon visibly spinning into place on a map that has
already arrived. Anything else that follows the view must honour that flag too.

**The counter-spin follows the nodes, not just the view.** It is applied when the view
*changes*, and a new act changes the **nodes** instead — `SetMap` frees every map point
and builds new ones, which have never been turned. Arriving into a view that is already
rotated, that toggle has already happened, so the new icons lie on their side with the
map until the player cycles the view by hand. `Refresh` therefore snaps any node it has
not seen before, which is also the only safe moment to capture a base: a node that new
has not been counter-rotated yet, so what it reads is the real tilt.

**A snap must kill the tween it is overriding.** Closing the map resets the view,
which starts a 0.55s tween pulling every icon back to its base rotation; the next open
snapped them a frame later and the surviving tween simply carried on writing
`rotation_degrees` and won. Symptom: correct on the first open, a quarter-turn out on
every one after. `_iconTweens` keeps the handle per icon so it can be killed first —
`MapZoom.AnimateTo` already did the same for the map's own tween, which is why the map
looked right while its icons did not.

**A focused node does not pulse, and with a mouse that is a lie.**
`NMapScreen.RefreshAllPointVisuals` ends by grabbing focus onto `DefaultFocusedControl`
— the first travelable node ahead — and `NNormalMapPoint._Process` reads focus as "the
cursor is on this one", easing that node's scale back to rest instead of pulsing it.
With a controller that is right: the reticle is sitting on it. With a mouse there is no
cursor on the map at all, so one of the two nodes you may move to simply stops inviting
the click while the other goes on pulsing, which is exactly how it was reported. The
grab is handed straight back on mouse and keyboard (`ReleaseNodeFocusForPointer`, from
a postfix on that same method and from the pointer's own first event).

**That release must be deferred, and it is the whole fix rather than a detail.** Every
grab it undoes lands *after* the moment the mod hears about it: map points carry
`focus_mode = All`, so **clicking one takes focus during GUI dispatch**, which is after
`_Input` where the pointer hook runs — and the zoomed grid hands focus back with a
`CallDeferred` of its own. Releasing on the spot lost both races, so a node clicked
while planning kept its focus, and its silence, until something else refreshed the
screen. That is why clearing the drawings appeared to fix it: the clear is a refresh.
`IsUsingDirectionalNavigation` is false **only** for `MouseAndKeyboard`, so keyboard-only
and controller keep their focus, and so does the zoomed grid, where a node holding focus
*is* the cursor.

**Map nodes only pulse and hover while no drawing tool is out.** That is
`NMapPoint.IsInputAllowed`, and it gates the "you can go here" pulse in `_Process`,
the controller reticle, and the history hover tip — every caller is a visual, none is
on the click path. For the quill the rule reads as "don't fight the pen" and it is
right: ink goes where the hand goes. The mod's tools are the other way round — the
whole gesture is aimed **at** nodes — so `MapPointHoverPatch` turns that false back to
true for the path tool and the eraser, and leaves the quill exactly native.

**Travel works in every view.** `BeforeMapPointSelected` lets a node through when
`IsEnabled` — the game offering it as a move — and only plans with the rest. It used to
swallow travel outright while zoomed, on the reasoning that the zoomed views were a
look at the act rather than somewhere to play from; once **Start in Wide View** — and
now the remembered view — could make one of them what every open lands in, that turned
into "zoom in first" on every single turn.
Hit testing goes through `Polyline`, so what can be hovered is exactly what is
drawn. Leaving the first leg *undrawn* while travel is live was tried and reverted:
it read as the plan having a hole in it rather than as an invitation to click.

`Reset` stays **tweened** where the map is staying — on map change and on open — because
watching it turn is what says where the view went. Snapping it upright in front of the
player was tried and is worse: more jarring, not less. Only the initial view snaps.
`Reset` still returns to Normal on dispose, or the game keeps a scaled, rotated map
after the mod is gone, and it cancels any hide in flight so the mod can never leave the
game's own map node transparent.

**Closing is the exception: the map is put back upright behind its own fade**
(`ResetOutOfSight`). Turning it in view is neither right nor wrong there, it is simply
awful — the screen is already sliding down and fading, and a quarter-turn out of the
wide view sweeps the whole act across and off the edge of the screen on the way. So the
map's alpha goes to nothing in 0.1s and the reset snaps behind it. That number is not
free: the game begins fading `TheMap` (which is its own `_mapContainer`) **0.1s** into
`AnimClose`, so this has to be finished by then. The alpha is deliberately left at zero
— `AnimOpen` tweens that node's modulate `.From(transparentBlack)`, so the way back in
restores it without being asked.

Because the reset now waits, **focus teardown had to be pulled out in front of it**:
`OnScreenClosed` deactivates the navigator itself, with `takeFocus: false`. The screen
is going, the game has already moved the active context on, and handing focus back to a
map node a tenth of a second later would take it from whatever is arriving.

**The Zoom button cycles three views** (Right Trigger or the button; every map open
starts Normal): Normal → Zoomed (whole act on screen) → Rotated (whole act on its
side, start left / boss right, a quarter-turn of `TheMap`). Transitions animate:
scale and rotation by tween, position by writing `_targetDragPos` and letting the
screen's own lerp chase it; every transform pivots on the map content's centre so
the combined tween cannot lurch. Both zoomed states are the controller mode: all
native scrolling and screen mouse handling is frozen, every drawn node — the whole
map, not just route members — becomes focusable in a four-way grid wired from the
drawn layout (`NodeNavigator`; in the Rotated view the wiring swaps axes so right is
bossward and up/down walk a floor), a gold ink ring marks the focused node, and the
cursor survives pin presses and the game's own focus grabs via a deferred re-grab.
All focus state is snapshotted before wiring and restored on exit, map change,
screen close, and dispose. Zoomed is planning, not moving:
`OnMapPointSelectedLocally` is suppressed while zoomed and select becomes a pin
toggle, travelable nodes included; travel requires cycling back to Normal.

**The replacement Legend** (`RouteLegendPanel`) defaults to bottom right on the native
`map_legend` parchment. Drag empty background with the left mouse button to reposition
it; icons, route columns and footer buttons retain their own input. The saved offset
survives map opens and restarts, and placement is clamped to the screen. **Move to
middle-right** places it below the toolbar. Opening or expanding the settings
dropdown does not move the legend. Changing that checkbox or resetting settings clears
the drag offset. The drawing-start patch keeps a mouse tool from starting a stroke underneath
a legend click, since its `_Input` runs before GUI dispatch. Transposed: type rows in
the native legend's order (unknown / shop / treasure / rest / monster / elite), one
column per route headed by its colored letter; with zero routes it shows the type
names instead, reading like the native legend. Route selection: up to
`BestPickPool` (10) candidates survive `MatchByPins`, and the best
`PathingOptions.LegendRoutes` (the **Routes per Page** slider: `LegendThreshold`, 5,
by default, `MaxLegendRoutes`, 10, at most — one per entry in `RouteColors`, so a page
never repeats a colour) are shown. The slider's last stop is **All**
(`PathingOptions.ShowAllRoutes`): the panel grows a column per route and colours
repeat, but the page is still `RouteLegendPanel.ColumnsThatFit` — the screen's width
less a slot for the hover preview — because a column past the screen's edge can be
neither read nor clicked. `RouteDisplay.Arrange` takes the page size without an upper
bound, and its page count is written so a huge one cannot overflow — ranked by pin hits first (a full match must never
lose its slot to a near-miss), then elites + fires, then "?" count; that ranking is
also the display order, and the remainder go down as backdrop. **The best five are
always named**, however wide the field: a large match set used to fall back to an
unlabelled union with an empty table, which answered "which of these is better?" with
silence at exactly the moment the question was being asked. The union view is now only
for **no pins at all**, where no route is a better answer than any other and the shape
of the whole act is the honest display. Type icon hover/focus fires the game's own
`HighlightPointType` broadcast. **Hover deepens, selection inks.** A hovered route
keeps its own colour, saturated (`PathOverlay.Emphasis.Hover`); only a locked one goes
to the game's traveled-path ink. Turning a route black on hover reads as a commitment
not yet made, and throws away the colour tying the line to its column at the very
moment the two are being matched. A hovered route with **no** column gets a headerless
one appended to the legend (`SetPreview`), drawn in `TraceColor` — deliberately
outside the route colours, and display-only, since a column that vanishes on the
next mouse move must not be lockable.

Hovering works **both ways**: a column lights its route
on the map, and a drawn route under the mouse lights its column — which is why the
pointer handler stands down while the pointer is over the legend (`Covers`), or it
would clear the column the legend had just lit. Map-side hit testing must use
`PathOverlay.RouteShift`, the same sideways offset the routes are **drawn** with:
against the shared centreline every route lies on top of every other and picking
between two neighbours is a coin toss. Its radius is `HoverRadius` (14), not the
pen's `SnapRadius` (55 by default, and a slider) — that one is scaled to a node and swallows whole bundles of
lines. Backdrop routes have no column but are hoverable too: they are drawn as merged
edges, so there is nothing per-route to light, and `ShowTrace` picks the one route out
over the top instead. Only the **run between two nodes** answers the pointer: hover is
off while a drawing tool is in hand (the mouse is drawing, not pointing, and lighting
whatever the stroke crosses fights the gesture) and off over a node (that is something
about to be clicked, and a route lighting under it makes the map twitch on the way to
every pin). The node radius comes from the node's own rect, not a constant, so it
tracks whatever the game draws. Column hover darkens the column (black 0.15),
locking gives it a `StyleBoxFlat` — a 4px border in the route's colour plus a fill of
the same colour at 0.42 alpha, both **deepened toward black** first. A plain wash in
the route's own colour is what it used to be, and it was invisible: half the palette
is pale, and pale over pale parchment reads as nothing. The border, not the fill, is
what makes a locked column unmistakable. **Locked and under the cursor is its own
state**: a pad moving onto the column it has already pinned otherwise gets no answer at
all — the lock's frame is already there, nothing changes, and the cursor is simply lost.
So that frame gets heavier (6px) and goes **lighter** rather than darker, the one place
in the mod a colour is lifted toward cream, because it is read against the darkened
frame of the same colour rather than against the parchment.

**Columns are headed by a mark, not a letter.** A dash of `map_dot` in the route's own
colour — a sample of the very line it stands for — and a **pin** once that route is
locked. The letters said nothing the colour did not, and cost a 28pt band to say it.
The dash texture runs along its own Y axis, so it is turned a quarter to lie across the
column.

**The pin is generated** (`PinIcon`), because the game has none: its map icon set is the
player's marker, a ping ring and the treasure X, and the ink ring that first stood in
for one already means "a node in the plan" out on the map. It is the round-headed
pointed marker every map has used for decades, drawn white on transparent so the legend
can tint it with the route's own colour. Its outline carries a low **fixed** wobble —
a ruled circle-and-cone reads as a web glyph dropped on parchment, and a random one
would shimmer between redraws.

**The panel fits its visible contents** (`FitPanel`), including short last pages and
folded one- or two-pin comparisons. Height follows the row block and visible footer
controls. Size changes interpolate over 0.18 seconds with cubic easing; the footer
widths and anchored position follow the same dimensions. A new target replaces the
tween from its current size, while repeated redraws keep the existing tween. Dragging
pauses resizing until release, and closing the map finishes it out of sight. The panel
clips its children while expanding so new columns stay inside the parchment.
`BottomPad` is deliberately larger than the inset at the top, because **the legend art's
torn lower edge eats into its own rectangle**: a margin measured off the control's
bounds ran the last row off the bottom of the parchment it was meant to sit on.

With no routes yet the panel is nothing but the six type names, so its width is those
names — **measured from the font** (`NamesWidth`), not reserved by a constant. A
constant generous enough for the longest of them in any font left a third of the
parchment blank at exactly the moment the panel has least to say.

**A locked table smoothly contracts to the locked columns.** The other
routes keep being drawn on the map. Three rules shape it. The fold is **armed by the
lock and performed only when
the player looks away** (`LookedAway`, from the pointer leaving `Covers` or from focus
leaving the panel): folding on the click itself would pull four columns out from under
a pointer still in the middle of comparing them, so the panel would jump away from the
cursor at the instant of choosing. Unlocking **expands at once**, since having asked
for the rest back you should not have to go and look elsewhere before they arrive. And
the **preview column survives the fold**, because it is only ever there while the
pointer is on some other route out on the map, which is exactly the comparison being
made.

Re-entering to compare alternatives re-arms the fold while any route remains pinned.
Repeated entry/exit must keep expanding and collapsing without a route or pin refresh
between visits; that refresh can otherwise mask a one-shot fold-state bug.

Because of the fold, a column's place in the row is no longer its route's index —
`_columnRoutes` carries the mapping and every hover, lock and mark goes through it.
The focus check is deferred a frame: whether focus left the *legend* cannot be answered
until the next control has taken it, or stepping from one column to the next would read
as leaving.

The native legend is
`Visible = false` for the view's lifetime (restored on dispose) and its hotkey
handler `OnLegendHotkeyPressed` is prefix-rerouted into this panel with the same
toggle semantics. Hovering or focusing a type icon also bands that whole row inside
the panel — the map-side pulse alone left controller focus invisible in the legend
itself.

In the Rotated view every node icon counter-spins a quarter turn in step with the
map tween so the art stays upright; base rotations (each node carries a small random
tilt) are captured on first sight — always outside the rotated state — and restored
on the way back. Toggling the view also kills any node hover tip left open, one
deferred frame later so the tip conjured by the mode's own focus grab dies too.

The route enumeration, any-pin filtering, and boss-tail dedupe live in
`PathingPlusCode/Pathing/` — pure logic, linked into `PathingPlus.Tests`, and the
part that must never regress silently.

Game coupling that a game update can move (verify after every update):

- Harmony targets: `NMapScreen.Open` / `SetMap` / `_Input` /
  `OnMapPointSelectedLocally` / `RecalculateTravelability` /
  `ProcessControllerEvent` / `OnLegendHotkeyPressed` /
  `OnMapDrawingButtonPressed` / `OnMapErasingButtonPressed` /
  `UpdateDrawingButtonStates` (the private ones patched by string name),
  `NClickableControl._GuiInput`, `NMapDrawings.ClearDrawnLinesLocal` /
  `UpdateCurrentLinePositionLocal` / `BeginLineLocal` / `StopLineLocal` /
  `CreateLineForPlayer` / `SetDrawingModeLocal`, `NMapPoint.IsInputAllowed`,
  `NControllerManager.GetLeftAnalogStickDirection`,
  `NControllerMapDrawingInput._Process`, and — for the shortcut —
  `NInputManager.DefaultHotkeyInputMap` (a property getter),
  `NInputManager.ModifyMKbKey` / `ModifyKbOnlyKey` / `ProcessHotkeyInput` /
  `ProcessFkbInput` (private), and `NInputSettingsEntry._Ready`.
- Language and fonts: `LocManager.Instance.Language` (the game's three-letter codes)
  and `MegaLabel._Ready` applying `FontManager`'s substitute font; see `ModText`.
- Loc tables: `settings_ui` (`INPUT_SETTINGS.INPUT_TITLE.pathing_plus_path_tool`) and
  `map` (`PATHING_PLUS_TOOL.title` / `.description`), both added through
  `LocTable.MergeWith` at the point of use. See `ModStrings`.
- Input registration: the action name `pathing_plus_path_tool`, `Key.Q`,
  `NInputSettingsEntry.commandToLocTitle`, and the three
  `NInputManager.remappable*Inputs` lists being **mutable `List<StringName>` behind an
  `IReadOnlyList`** — if that ever becomes a genuinely immutable collection the row
  cannot be added, and the mod says so in the log rather than failing.
- Reflection: `NInputManager._mKbInputMap` / `_fKbInputMap` and the `DefaultHotkeyInputMap` / `DefaultKbOnlyInputMap` getters, `NMapScreen._mapPointDictionary`, `NMapScreen._targetDragPos`, and for
  the zoom-in snap to the current row `NMapScreen.GetRowScrollPos(int)` (0.113) or
  `NMapScreen._distY` (0.111) — see `GameCompat.RowScrollTarget`.
- Scroll assumptions: the `_targetDragPos` clamp range [-600, 1800], and on 0.111 the
  "-600 + row * _distY" current-row formula that `GetRowScrollPos` replaced.
- **Supported game versions.** `min_game_version` is 0.111.0, and the mod runs on
  **both branches**: as of 2026-12-11 the default (`public`) branch is 0.111.1 and the
  beta is 0.115.0. The Workshop item's Steam branch range is therefore empty — no
  minimum, no maximum, which is what a new upload gets by default. Until 2026-11-18 main
  was 0.107.1, which the loader refuses, and each uploaded version had its minimum branch
  set to `public-beta` on the item's change notes page; do that again only if main falls
  below `min_game_version`. Never set it through `workshop.json` (see
  `docs/sts2-modding.md`).
- **One build serves every supported game version** (0.111 main, 0.115 beta, and 0.113
  and 0.114 before it). Where the builds differ, the
  call goes through `GameCompat` / `GameArt` by name and takes whichever form the running
  game has; never call a member that differs between them directly. A direct call
  compiles against whichever `sts2.dll` is installed and then throws
  `MissingMethodException` on the other build — inside `Guard.Run`, so all anyone sees
  is a feature that quietly stopped working. The known differences:
  `NHotkeyManager.Push/RemoveHotkeyReleasedBinding` (0.113 added a trailing
  `long sequence = 0` and made Remove return it; 0.114 added a `Node owner` after the
  hotkey, so `GameCompat` takes the owner and fills arguments by type), the row scroll
  above, and the
  `compressed` atlas (renamed `compressed_atlas` in 0.113 and flattened, so
  `compressed.sprites/map/map_dot.tres` is now `compressed_atlas.sprites/map_dot.tres`).
  0.115 needed nothing new: its `[sts2]` member references are identical to the 0.114
  build's, and every Harmony target, reflected member, node path and resource above is
  unchanged. Its map changes are behavioural and the mod follows them for free —
  `SetMap`'s layout moved into `LayOutPoints` and the first floor (the start's children)
  is no longer jittered, which routes pick up because endpoints are read from the live
  nodes (`EndpointOf`); the scroll lerps now clamp their weight to [0, 1], with the same
  [-600, 1800] rubber band. `NHotkeyManager` caches `MegaInput.AllInputs` as
  `StringName`s, which changes nothing for the mod's action, since it is not in that list.
  To check a new build, compare the mod's `[sts2]` member references between a DLL
  built against the old game and one built against the new (`ilspycmd -il`): any
  difference is a signature that moved. The installed DLL in `mods/PathingPlus/` is a
  ready-made "old" build. Decompiled source carries doc comments in some versions and
  not others, so strip `///` lines before diffing two of them.
- Input actions: `Controller.rightTrigger` for Zoom, `Controller.lStickPress` **and**
  `MegaInput.peek` (Steam Input commonly binds L3 to peek, so the game's own stick
  click never fires — the same class of gap as the analog stick) to reach for the
  mod's own pair: anything else in hand (or nothing) gives the path tool, and the path
  tool gives the eraser. The native quill is one press away on the toolbar, and a
  cycle of four is a cycle nobody arrives anywhere in. Also `MegaInput.confirm` for the
  legend, and the `raw_l_stick_*` axes for the quill. A trigger is an axis, so it needs
  a held latch or one pull fires repeatedly.
- **Build the tool switch by hand, and set the mode last.** `SwitchTool` stops every
  live `NMapDrawingInput`, clears the screen's `_drawingInput`, creates and adds the
  new tool itself, then calls `SetDrawingModeLocal` **after** the node is in the tree.
  The screen's own `OnMapDrawingButtonPressed` / `OnMapErasingButtonPressed` are not
  used: they stop the old tool and start the new one in one call with the mode set in
  the middle, so any teardown landing late resets the mode to `None` and the new tool
  throws *"Player 1 is not currently in a drawing mode"* on its first stroke — a quill
  that draws nothing and an eraser that erases nothing. Do not add a patch that stops
  "leftover" tools on `_EnterTree`; that was tried and it clobbered the mode of the
  tool that had just arrived, breaking the game's own buttons too.
- **Do it deferred.** The switch frees and adds nodes, which cannot happen during
  input processing: a node added there is created but never entered.
- The quill's cursor moves in **screen** space at a fixed 700 px/s, which crosses
  proportionally more map as the zoom shrinks it. `QuillSpeedPatch` measures the step
  the game just took and rescales it by `TheMap.Scale`, covering every input source
  without replicating the movement logic.
- `NControllerManager.GetLeftAnalogStickDirection` is postfixed so the **left stick
  drives the drawing quill**. The quill already asks for that reading and only falls
  back to the d-pad when it is near zero; the gap is that under Steam Input the
  strategy returns a Steam *analog action*, so a controller config that binds the
  left stick elsewhere reports zero forever while the d-pad (digital actions) still
  works. The postfix fills a zero reading from Godot's raw axes, and only while the
  map is open with a quill or eraser in hand — every other screen's input is
  untouched.
- Controller glyphs go through `HotkeyGlyph`, never `NHotkeyIcon.UpdateInput`:
  `NInputManager.GetHotkeyIcon` only resolves **remappable actions**, so a raw button
  (the right trigger) returns null and the native icon keeps its placeholder art,
  silently showing the south face button. `NControllerManager.GetHotkeyIcon` reads
  the controller config's glyph map and is the fallback that makes raw buttons
  render as themselves.
- Node paths: `TheMap`, `TheMap/Points`, `MapLegend/Header`, `MapLegend/LegendItems`,
  and the drawing tray: `%DrawingTools`, its `HBoxContainer` and that box's
  `DrawButton` / `ClearButton`, plus `DrawingToolsHotkey`.
- Tray geometry: the tray is a bottom-left nine-patch of fixed width whose button row
  and hotkey glyph are anchored to its **centre**, so `PathToolButton` grows it by one
  60px slot, spreads the row half a slot each way, and pushes the glyph back half a
  slot — and puts all three back on dispose. Any change to those scene offsets moves
  this.
- **Never keep a game resource in a field.** On every room change `PreloadManager`
  calls `Dispose()` on assets the next room does not list, and on everything fetched
  through its cache without being preloaded (another mod's load counts). Godot has one
  managed wrapper per native object, so that kills the mod's reference too, and the next
  use throws `ObjectDisposedException`. The legend once held the header font this way —
  a table blank until save and reload, and since the throw came out of the open's
  refresh, a map that kept opening zoomed in. Read fonts and textures at the point of
  use (`GameFont`, `GameArt`, `MapIcons`); a resource the mod generates itself is fine.
- Resources: `images/atlases/ui_atlas.sprites/map/icons/map_*.tres`,
  `images/atlases/ui_atlas.sprites/map/map_legend.tres` (replacement legend bg),
  `map_dot.tres` and `map_circle_4.tres` from the compressed atlas (two paths, see
  `GameArt`),
  `images/packed/common_ui/submenu_panel_short.png` (the toolbar tray, the settings
  panel, and the help panel), `images/ui/reward_screen/reward_item_button.png` plus
  `hsv.gdshader` (the view button's face),
  `images/atlases/ui_atlas.sprites/top_bar/top_bar_settings.tres` (the gear),
  `images/atlases/ui_atlas.sprites/top_bar/top_bar_map.tres` (the path tool's icon,
  redrawn at runtime by `PathToolIcon` — see below), `images/ui/tiny_nine_patch.png`,
  and the `StsColors` palette.
- **The path tool's icon is computed, not shipped.** `PathToolIcon` reads the top bar's
  map sprite out of the atlas and redraws it as single-colour line art plus a glow
  copy, in the idiom of `drawing_quill.png` and friends: the silhouette is eroded and
  subtracted from itself to give an even contour, the near-black dashes and X are
  lifted by a luminance ramp, and the glow is the result blurred and brightened
  underneath itself (fitted against the game's own glow pair — a Gaussian of about
  6.5px at 1.6 gain reproduces it to within a couple of levels out of 255). This keeps
  the mod carrying no copy of Mega Crit's art and needing no `.pck` to hold one. It is
  guarded twice over, because the engine reports most of these failures by pushing an
  error rather than throwing: the result is checked for having any ink on it at all,
  and the button falls back to the untreated sprite when it has none.
- Scroll behavior: plan mode writes `_targetDragPos` directly and assumes the
  [-600, 1800] clamp range from `UpdateScrollPosition`.

### Surfaces to audit

- The map screen overlay: route dot runs (individual colors, union view above the
  legend threshold, ink highlight / fade states) and rust pin rings — which yield on
  directly-travelable nodes while `IsTravelEnabled`, so the game's own travel
  markers stay unambiguous; the pin itself keeps filtering.
- The routes panel: header count, hint line, up to a page of route columns (check 5, 10 and All with a wide fork), lock marker,
  hover/focus/select behavior, and its focus chain from the native map legend.
- Column heads: a dash in the route's colour, the pin ring on the locked one, and a
  locked column under the cursor plainly different from a locked one that is not —
  check that last one with a pad, which is where it matters.
- The panel's size at one, five, ten and zero columns: plans fit the visible columns and
  footer controls, and the plain legend fits the type names. Check smooth expansion,
  contraction, rapid reversals, hover previews and footer widths during the tween.
- Background dragging, control clicks without dragging, no drawing through the
  legend with a tool selected, saved placement, screen-edge clamping, and the
  middle-right preset staying put with settings closed, open and Advanced expanded.
  Check dragging during a resize and closing/reopening before a tween ends. Check the
  checkbox and scrolled settings with controller focus too.
- The fold: locking leaves the table full while the pointer stays on it, folds to the
  locked column once the pointer leaves, and expands the moment it is unlocked. The
  same with a pad, driven by focus leaving the panel rather than the pointer — and
  stepping between columns must not count as leaving. Folded, the locked column must
  still hover, mark and unlock as itself, and a preview column may appear beside it.
  Check a refresh while folded (travelling, zooming) keeps the right column.
- The routes table: column header icons, per-row counts (zeros dimmed), fixed
  category order, row hover/focus/select, and the vertical icon-column tooltip
  (boss at top) with its position and clamping.
- Persistence: pins and locked route restored only onto their own map, pruned when
  stale, saved on every change; the Clear button empties the file's pin list too.
- **Finish an act with the map left in the wide view.** The new act's icons must be
  upright the moment its map appears, without touching the view — they are new nodes
  arriving into an already-rotated view, which is its own case and not covered by
  toggling.
- Closing the map from the wide view: no turn should be visible at all, and none of
  the act should sweep off the edge on the way out. Reopen immediately afterwards and
  the map must come back at full opacity, in that same wide view, with its icons
  upright. Close from Normal too, where nothing should fade early.
- The remembered view: zoom out, close the map and reopen it — the same one of the two
  zoomed states comes back, the button's label agrees, and the node grid is wired for
  it. Travel a floor, and finish an act. Then restart the game, where the first open
  must go back to whatever **Start in Wide View** says, and toggling that setting
  mid-run must land on the next open rather than the next launch.
- The Zoom button: label states, its Right Trigger glyph (controller only), full-map
  framing at any act size, drag/wheel while zoomed, and the snap back to the
  current row.
- The settings gear and its panel: both pull-downs and every slider, the Advanced
  fold and the panel resizing with it, live redraw, persistence across restarts, and
  manual (Auto Path off) planning with zero, one, and several pins.
- The help badge: hover shows and unhover hides the panel, a click pins it open, and
  the text neither overruns the parchment nor wraps a word per line.
- Every surface above in each shipped language (zhs, zht as well as English): labels
  fit their buttons and rows, the legend's name column fits the translated names, the
  help panel's Chinese wraps between characters with no stray spaces, and punctuation is
  full-width where the game's own is.
- Controller mode: the Right Trigger hotkey, all-node focus wiring and its
  restoration, the gold cursor ring, cursor retention across pin presses,
  select-to-pin versus select-to-travel, and the frozen native scroll/mouse
  handlers while zoomed — which must keep letting a right/middle **press** through
  in Drawing mode, since `_GuiInput` is where a stroke is created and freezing it
  wholesale kills drawing in both zoomed views.
- The drawing tray with its fourth button: the tray's width and the hotkey glyph's
  place in it, the icon's idle / hover / focus / selected states, exactly one lit icon
  at a time, the focus chain on from Clear, its hover tip appearing where the other
  three do (and not taking theirs down with it), naming the currently bound key the way
  the native two name their mouse buttons, and the tray restored to its own width when
  the view is disposed.
- The drawing trail: ink under the pen in the character's own colour, reading as one
  continuous stroke rather than beads, gone within a second, drifting onto the nearest
  step, even density at any drawing speed, no lag behind the cursor, nothing left
  behind when a stroke ends, and the whole thing off when the setting is off. Pause
  mid-stroke and the ink must still fade. Check it in the rotated view too — the lines
  live inside `TheMap`, so they inherit its transform. Every slider under Advanced
  should change what it says it changes, and survive Reset to defaults.
- The shortcut: Q by default, its row in Settings → Input reading "Pathing Plus: Path
  Tool" with a binding in the mouse-and-keyboard column, a dash in the keyboard-only
  column and no controller binding, rebinding it, Reset to Default returning it to Q,
  the binding surviving a restart, and the key doing nothing while the map is closed or
  covered by the pause menu. Open Settings → Input **after** switching language too:
  that is the case the loc entry is re-asserted for.
- The path tool in all three views: stroke snapping, no native ink left behind, press
  again to put it down, and neither disturbing pan/zoom.
- One node per floor from one stroke, at any Pen Snap: draw between two nodes of a
  floor and only the nearer is taken; carry on to the other and the pick moves rather
  than doubling; draw straight through a node and on upward and it keeps its floor.
  A pin made earlier must survive a later stroke passing its floor.
- The eraser doing both jobs: lifting pins and cutting steps, and rubbing out the
  game's own ink in the same stroke. Cutting the last step to a node must deselect it;
  a node selected on its own, with no lines yet, must survive an erase somewhere else
  on the map.
- The quill left native: it draws ink, it plans nothing, and map nodes go back to not
  pulsing under it.
- **Right-Drag Draws Paths** on and off: right-drag picking up the path tool versus the
  quill, middle-drag always the eraser, and neither leaving the toolbar lit once the
  button is released.
- Every travelable node pulsing, at the moment travel is granted: open the map right
  after a Neow bonus with a route already drawn, and both next nodes must pulse. Also
  **click a node, then travel until it becomes a destination** — the click's own focus
  grab is the case that survived the first attempt at this. Then
  the same on a pad, where the focused one must **not** pulse — it has the reticle.
- Interactions with native map input: travel clicks on travelable nodes, drag-to-pan,
  every drawing tool (pins must not fire during them), and travel animation.
- Multiplayer map voting and the FTUE first-map flow (pins must stay inert there).

## Mod UI: match the game

Treat the game's existing UI as the design system for this mod.

- Prefer duplicating or instantiating native game scenes, controls, textures,
  frames, hover tips, labels, buttons, selection outlines, and animations.
- Use the game's `MegaLabel`/`MegaRichTextLabel` fonts and theme values. Do not
  introduce generic Godot controls, arbitrary fonts, improvised colors, or
  custom panel styling when an equivalent game element exists.
- Before creating a UI element, inspect the installed game/decompiled source
  and find the closest native screen or widget to use as the reference.
- Preserve native interaction behavior: hover animation, click handling,
  focus behavior, tooltips, dismissal, input capture, and selection feedback.
- If a native element is duplicated outside its original container, reset all
  inherited anchors, offsets, scale, rotation, minimum size, and mouse filters,
  then explicitly center its label after it has a real layout size.
- Selection state must be visually unmistakable and should reuse the relevant
  native selection outline or reticle. Do not layer multiple independent
  selection indicators.
- Prefer native hover tips for contextual details instead of persistent tiny
  overlays. Persistent information belongs in the screen's native information
  strip or another established game surface.

UI work is not complete until it has been inspected in-game at the target
resolution and checked for overlap, centering, clipping, input leakage, hover
behavior, and consistency with adjacent native UI.

## Dense information: use structure and alignment

When presenting several related values, optimize for scanning.

- Prefer tables or explicit columns over prose-like runs of labels and values.
- Keep row labels left-aligned and numeric values right-aligned.
- Give numeric columns enough fixed or proportional width that values line up
  against the right side of their containing panel.
- Center controls within their rows and center text within button bounds.
- Use concise visible labels when space is limited and put the longer
  explanation in a native tooltip.
- Avoid placing important text over detailed card art. Use native dark
  backgrounds, information strips, or tooltip frames for legibility.

## Directional changes apply across the whole mod

A product or visual direction is a mod-wide rule unless the request explicitly
limits it to one screen.

Do not fix only the screenshot or screen where the inconsistency was reported.
Search for every implementation of the old wording, style, calculation, or
interaction and update or intentionally exempt each one. Keep shared behavior
in shared helpers where practical so screens cannot silently diverge.

For every directional change, audit all equivalent surfaces of this mod — see
**Surfaces to audit** above — including buttons, labels, selection state, hover
tips, persistent overlays, bottom information text, empty states, and
keyboard/controller dismissal.

## Version, verification, and GitHub

Every new mod version must be committed and pushed to this repository during the
same task.

1. Keep the manifest version and any displayed/logged version in sync.
2. Update user-facing documentation when behavior or controls change.
3. Build the mod and run its test suite before committing.
4. Check `git diff --check` and review the complete scoped diff.
5. Commit only the intended project files; preserve unrelated and untracked
   user files.
6. Push the active branch to GitHub and report the commit hash.

Do not describe a version as complete if it exists only in the working tree.
A local game deployment is separate from a GitHub release. Always deploy a
verified mod build when the game is not running, even if the user did not
separately request deployment. Verify the installed manifest and DLL after
copying. If the game is running, do not terminate it to replace a locked DLL;
report that deployment is pending instead.

## Steam Workshop

The `workshop/` directory is this mod's uploader workspace. See
`docs/sts2-modding.md` for what each file means.

- Never change the manifest `id` once the mod has been published. It is the
  Workshop item's identity, the install folder name, and the DLL filename.
- `workshop/mod_id.txt` is created by the uploader on the first publish and must
  be committed. Losing it orphans the published item and the next upload creates
  a duplicate.
- Stage uploads with `scripts/package-workshop.ps1`. It rebuilds Release and
  populates `workshop/content/`. Do not hand-copy files, and do not ship the
  `.pdb`.
- Fill in `changeNote` in `workshop/workshop.json` before every update; it is
  the changelog subscribers see.
- Bump the manifest version and push to GitHub before uploading, so the
  published version always corresponds to a commit.
