# Gamepad Glyphs for Godot 4

![Button prompts drawn by the add-on](media/preview.png)

Controller button prompts drawn in code. The add-on works out which pad the player is holding
(Xbox, PlayStation or Nintendo style) and draws the right prompt for it, with no texture files.

## The problem

A game that says "Press A" is wrong for a player holding a DualSense, and wrong in a different way
for a player holding a Switch Pro Controller, where A is a different button. The usual fix is a
texture pack per pad family: dozens of images to import, keep at the right scale for your art, swap
at run time and re-export whenever the style of the game changes. You also have to decide which
set to show, and Godot gives you only a device name.

## What this does instead

Two scripts, no assets:

- `GamepadKind` decides which family of pad is in use, tracks whether the player last touched a pad
  or the keyboard and mouse, and names each button the way that family's pad prints it.
- `GamepadGlyph` draws each button as a small pixel grid (a round face button, a bumper, a trigger,
  a stick, a D-pad, the menu buttons) through two callables you supply: one that fills a rectangle
  and one that draws a centred caption. Your fonts and colours are used, so the prompts match your
  game. It also lays out hint text written with tokens, such as `"Press {A} to jump"`.

The glyphs are plain shapes and letters: coloured letter buttons for the Xbox family; a cross,
circle, square and triangle for the PlayStation family; letters in Nintendo's positions for the
Nintendo family. No maker's logo or artwork is included.

## Install

Copy `addons/gamepad_glyphs/` into your project's `addons/` folder (or install it from the Asset
Library, which does the same). There is no editor plugin to enable: both scripts declare a
`class_name`, so `GamepadKind` and `GamepadGlyph` are available everywhere once the editor has
scanned the files. Godot 4.6 is what the tests run on; nothing in the code is known to need more
than 4.2, but older versions are not tested.

## Usage

```gdscript
extends Control

var _painter := {
	"fill": func(r: Rect2, c: Color) -> void: draw_rect(r, c),
	"label": func(box: Rect2, text: String, ink: Color) -> void:
		draw_string(get_theme_default_font(), Vector2(box.position.x, box.end.y - 1.0), text,
				HORIZONTAL_ALIGNMENT_CENTER, box.size.x, int(box.size.y), ink),
}

func _input(event: InputEvent) -> void:
	GamepadKind.note(event)      # every event: tracks which device was used last
	queue_redraw()

func _draw() -> void:
	if GamepadKind.pad_last:     # a pad was the last thing touched: show its buttons
		GamepadGlyph.paint("A", Vector2(20, 20), _painter, 4.0)
```

`paint` picks the family of the pad in use by itself. Pass a family to draw a particular one, for
instance one per seat in local multiplayer: `GamepadGlyph.paint("A", at, _painter, 4.0, false,
GamepadKind.family_of_device(device))`.

`demo/demo.gd` is a complete example: every button, a laid-out hint line, and held buttons drawn
pressed in. Open the project in Godot and run it; Tab cycles through the families.

## Tokens

A button is named by its place on the pad, using the Xbox names, because that is the layout Godot
reports for every pad: `JOY_BUTTON_A` is the bottom face button on all of them.

| Token | Place | Xbox | PlayStation | Nintendo |
|---|---|---|---|---|
| `A` | bottom face button | A | Cross | B |
| `B` | right face button | B | Circle | A |
| `X` | left face button | X | Square | Y |
| `Y` | top face button | Y | Triangle | X |
| `LB` `RB` | bumpers | LB RB | L1 R1 | L R |
| `LT` `RT` | triggers | LT RT | L2 R2 | ZL ZR |
| `LS` `RS` | sticks | LS RS | LS RS | LS RS |
| `DPAD` | D-pad | DPAD | DPAD | DPAD |
| `START` | right menu button | Start | Options | + |
| `BACK` | left menu button | View | Create | Minus |

Only the name changes between families. What a button does stays with its place, so you write your
input map and your hints once.

## API: GamepadKind

Everything is static. `Family` is `{ KEYBOARD, XBOX, PLAY_STATION, NINTENDO }`.

| Member | What it does |
|---|---|
| `note(event, now = -1.0)` | Call for every `InputEvent`. Updates `pad_last` and `pad_device`. `now` is your own clock in seconds, recorded in `hands_at`; leave it out to use the engine's ticks. |
| `pad_last` | `true` once a pad was the last thing used, `false` after a key, a mouse button, a touch or a real mouse move. |
| `pad_device` | The device index of the pad used last, `-1` before any. |
| `hands_at` | When `pad_last` last changed. |
| `family_now()` | `KEYBOARD` unless a pad was used last, otherwise that pad's family. |
| `family_of_device(device)` | One pad's family. Xbox when nothing identifies it, or when `device` is negative. |
| `family_of_name(name)` | The family from a name as `Input.get_joy_name` gives it. `KEYBOARD` for an empty name. |
| `family_of_guid(guid)` | The family from an SDL GUID's vendor id. `KEYBOARD` when the vendor says nothing. |
| `glyph_family(f = -1)` | The family to draw in: `f`, or `family_now()` when `f` is negative, with `KEYBOARD` drawn as Xbox. |
| `label(token, f = -1)` | The button's name on that family's pad: `"A"`, `"Cross"`, `"L1"`, `"Options"`. |
| `token_of(button)` | A `JoyButton` (or `GamepadKind.LT` / `GamepadKind.RT`) as its token; `""` for a button with no glyph, such as the guide button. |
| `place(token)` | A face button's place (0 bottom, 1 right, 2 left, 3 top), `-1` for other tokens. |
| `connected()` | The device indices of the pads plugged in. |
| `name_of_device(device)`, `guid_of(device)` | The pad's name and SDL GUID. |
| `watch()` | Call once to have hot-plug events re-sent on `events`. |
| `events` | An object with the signals `hands_changed(pad: bool)`, `connected(device: int)` and `disconnected(device: int)`. A static class cannot own signals, so they live here. |
| `use(pad, now = -1.0)` | Set `pad_last` yourself, for a debug switch or a settings screen. |
| `forced_family` | Set to a `Family` value to override every answer (a player's own choice in a settings menu, a screenshot run). `-1` turns it off. |
| `test_pads`, `test_names`, `test_guids` | Stand-ins for the connected pads and their names and GUIDs, for tests that run without hardware. |
| `reset()` | Back to no pad, no forced family and no stand-ins. |
| `TOKENS`, `FACES`, `LT`, `RT`, `STICK_DEAD`, `MOUSE_DEAD` | The token list, the four face tokens, the trigger ids (100 and 101), and the two dead zones (0.5 of an axis, 12 pixels of mouse travel). |

The dead zones are there so the prompts do not flicker: a stick resting slightly off centre does
not count as using the pad, and a mouse nudged a few pixels does not take the prompts back.

## API: GamepadGlyph

Everything is static. `family` is a `GamepadKind.Family`; a negative value means
`GamepadKind.glyph_family()`.

| Member | What it does |
|---|---|
| `paint(token, at, painter, cell = 2.0, held = false, family = -1, palette = PALETTE, snap = 2.0)` | Draws one glyph with its top left at `at` and returns the `Rect2` it covers. `cell` is the size of one grid cell in canvas pixels. `held` draws it pressed in: one cell lower, face lit. `at` is rounded to a multiple of `snap`. |
| `size_of(token, family = -1, cell = 2.0)` | The glyph's size. A face button is 9 by 9 cells, a bumper 13 by 8, a trigger 11 by 9. |
| `fit_cell(token, size, family = -1, snap = 2.0)` | The largest cell, a multiple of `snap`, at which the glyph fits in `size`. |
| `is_token(word)` | Whether a word is a token in braces, such as `"{A}"`. |
| `words(text, family = -1)` | The hint with its tokens said as words, for text that wraps: `"Press {A}"` becomes `"Press Cross"`; `{LS}` becomes "the left stick". |
| `special(text, icons = [])` | Whether the text holds a token or one of your own icon words. |
| `pieces(text, icons = [])` | A one-line hint split into `{"words": ...}`, `{"token": ..., "tail": ...}` and `{"icon": ..., "tail": ...}`. The tail is punctuation that directly follows a token. |
| `lay(text, x, hooks, icons = [], gap = 4.0)` | Lays a hint out on one line from `x` and returns the x where it ends. `hooks` holds callables that draw (or only measure) each piece at the x given and return its width: `words(text, x)`, `token(token, x)`, `tail(text, x)`, and `icon(word, x)` if you pass `icons`. |
| `shape(token, family)`, `face(token, family, palette)`, `mark(token, family, palette)`, `letter(token, family, palette)` | The parts `paint` is made of: the grid, the face colour, the PlayStation mark and the letter with its ink. Use them to draw a glyph some other way. |
| `PALETTE` | The default colours. |

## Fonts and colours

The add-on never loads a font and never touches a canvas. You pass a painter, a `Dictionary` with
two callables:

- `fill(rect: Rect2, colour: Color)` draws one filled rectangle. It is called once per run of one
  colour along a row of the grid, top to bottom.
- `label(box: Rect2, text: String, ink: Color)` draws the button's letters centred in `box`, in
  whatever font and size you like. It is optional: leave it out and the buttons are drawn blank.

Inside a `_draw()` these are usually `draw_rect` and `draw_string`. They could equally write into
an `Image`, or record what was drawn for a test.

Colours come from a palette, a `Dictionary` with these keys: `outline`, `body`, `cap`, `a`, `b`,
`x`, `y` (the Xbox face buttons), `cross`, `circle`, `square`, `triangle` (the PlayStation marks),
`light` and `dark` (letter inks). To change some, copy the default and replace keys:

```gdscript
var palette := GamepadGlyph.PALETTE.duplicate()
palette["outline"] = Color.BLACK
GamepadGlyph.paint("A", at, painter, 4.0, false, -1, palette)
```

## How detection decides, and its limits

1. The name. A name containing "xbox" or "xinput" is Xbox (checked first, because Microsoft's pad
   is called "Xbox Wireless Controller" and Sony's is called "Wireless Controller"). "dualsense",
   "dualshock", "playstation", "wireless controller", "ps4" or "ps5" is PlayStation. "pro
   controller", "joy-con", "nintendo" or "switch" is Nintendo. Any other name is Xbox.
2. The vendor id. When the name gave Xbox or nothing, the USB vendor in the pad's SDL GUID is
   read: Sony (054c) is PlayStation and Nintendo (057e) is Nintendo.
3. Otherwise Xbox. That covers XInput pads, a Steam Deck's built-in controls, Steam Input's
   virtual pads and unknown pads, most of which print A, B, X and Y in the Xbox places.

Limits worth knowing:

- Steam Input presents every pad as a virtual Xbox pad unless the player turns it off for your
  game, so a DualSense behind Steam Input is detected as Xbox. On Windows, a pad seen through
  XInput reports no vendor either.
- Third-party pads in a PlayStation or Nintendo layout are detected only if their name or vendor
  id says so. A licensed pad with its maker's own vendor id and a neutral name is drawn as Xbox.
- The name lists are short and matched as substrings, so an unusual name can be misread.
- Only three families are drawn. There are no glyphs for the guide button, paddles, a touchpad or
  motion controls, and none for keyboard keys.
- The Nintendo family swaps the letters, not the actions. If you want "confirm" on the right-hand
  button for Nintendo players, remap it in your input map.

Because detection can be wrong, give players a setting that sets `GamepadKind.forced_family`.

## Running the tests

The tests need only Godot; there is no test framework to install.

```
godot --headless --path . --import
godot --headless --path . --script tests/run.gd
```

The first command lets Godot register the two `class_name` scripts and is needed once in a fresh
checkout. The second loads every script and scene in the repository as a compile check, then runs
`tests/test_gamepad_glyphs.gd`, and exits non-zero if anything failed. The same two commands run
in GitHub Actions on Godot 4.6.2 (`.github/workflows/tests.yml`).

## Licence and trademarks

MIT; see `LICENSE`.

Xbox, PlayStation, DualSense, DualShock, Nintendo, Switch, Joy-Con and Steam Deck are trademarks of
their respective owners, used here only to say which controllers are supported; this project is
not affiliated with or endorsed by any of them.
