class_name GamepadKind
extends RefCounted
## GamepadKind: which controller is in the player's hands, and what its buttons are called.
##
##   GamepadKind.note(e, now)               every InputEvent, from the game's _input: who is playing (now: the game's clock)
##   GamepadKind.pad_last                   true once a pad was the last thing used (the hints show its buttons)
##   GamepadKind.pad_device                 the pad used last (Godot's device index), -1 before any
##   GamepadKind.family_now()               KEYBOARD, or that pad's Family (XBOX, PLAY_STATION, NINTENDO)
##   GamepadKind.family_of_device(dev)      one pad's own Family (each seat of local play draws its own)
##   GamepadKind.family_of_name(name)       from Input.get_joy_name; family_of_guid(guid) from its SDL GUID
##   GamepadKind.glyph_family(f)            the Family to DRAW in: f, or family_now(), Xbox for KEYBOARD
##   GamepadKind.label(tok, f)              a button's name on that family's pad: "A", "Cross", "B", "L1", "Options"
##   GamepadKind.token_of(button)           a Godot JoyButton (or LT/RT) as its token: JOY_BUTTON_X -> "X"
##   GamepadKind.connected()                the pads plugged in (test_pads in a test); name_of_device(dev)
##   GamepadKind.watch()                    once: hot-plug reaches GamepadKind.events.connected / disconnected
##   GamepadKind.events.hands_changed(pad)  the hands changed (pad_last flipped)
##   GamepadKind.use(pad, now)              say who is playing (a debug panel, a command-line switch)
##   GamepadKind.reset()                    back to no pad, no fakes (a test's setup)
##
## Its drawing is GamepadGlyph (gamepad_glyph.gd).
##
## ── TOKENS: A BUTTON BY ITS PLACE ──────────────────────────────────────────────────────
##
## A hint names a button by its PLACE on the pad, in Xbox's names, because Godot (SDL) reports
## every pad in that layout: JOY_BUTTON_A is the BOTTOM face button on a DualSense and on a Switch
## Pro Controller alike. So a game's map is written once:
##
##   A B X Y     the face buttons: bottom, right, left, top    LB RB   bumpers    LT RT   triggers
##   LS RS       the sticks (pressed, or the stick itself)      DPAD    the D-pad
##   START       Start / Options / +                            BACK    View / Create / Minus
##
## and each FAMILY says that place its own way (label): Xbox's letters; PlayStation's Cross,
## Circle, Square, Triangle, L1/L2, Options, Create; Nintendo's letters where NINTENDO prints them
## (its A is on the RIGHT, so the bottom button is called B, and X/Y swap the same way), L/ZL, +
## and Minus. Only the NAME moves: what the button does stays with its place, which is what a
## player's thumb knows.
##
## ── THE FAMILY ─────────────────────────────────────────────────────────────────────────
##
## From the pad's name (DualSense, DualShock, "Wireless Controller", PS4/PS5 -> PlayStation; Pro
## Controller, Joy-Con, Nintendo, Switch -> Nintendo), then, when the name says only Xbox or nothing,
## its SDL GUID's USB vendor (bytes 4-5, little-endian: Sony 054c, Nintendo 057e). Anything else is
## Xbox: XInput, a Steam Deck's own controls (Valve prints A B X Y in Xbox's places), Steam Input's
## virtual pads, an unknown pad. `forced_family` (>= 0) overrides every answer (a debug panel's
## choice, a player's setting, a screenshot run).
##
## ── WHOSE HANDS ────────────────────────────────────────────────────────────────────────
##
## note(e) sets pad_last true on a pad button press or a stick/trigger past STICK_DEAD (and
## remembers which pad), and false on a key press, a mouse button, a touch, or a REAL move of the
## mouse: MOUSE_DEAD pixels in all since the pad was last used. A pad resting a hair off centre, or
## a mouse nudged by a bump on the desk, changes nothing, so the hints never flicker between the two.
## `hands_at` is when they last changed: the `now` note() was given (seconds; a game passes its own
## unscaled clock), or the engine's ticks when it passes none. (No clock is STORED as a Callable: a
## static var holding a lambda keeps its script alive past exit, and Godot reports the leak.)
##
## ── TESTS ──────────────────────────────────────────────────────────────────────────────
##
## A headless run has no pads. `test_pads` (non-empty) is the list connected() returns, and
## `test_names` / `test_guids` stand in for the drivers' answers per device. Injected events
## (Input.parse_input_event) reach note() like real ones.

enum Family { KEYBOARD, XBOX, PLAY_STATION, NINTENDO }

## Every token, in the order a legend lists them.
const TOKENS: Array[String] = ["A", "B", "X", "Y", "LB", "RB", "LT", "RT", "LS", "RS", "DPAD", "START", "BACK"]
## The face buttons by place: 0 bottom, 1 right, 2 left, 3 top.
const FACES: Array[String] = ["A", "B", "X", "Y"]
## The triggers are axes; these ids stand for them where a button id is wanted (past every JoyButton).
const LT := 100
const RT := 101
## A stick or trigger past this is a pad in your hands.
const STICK_DEAD := 0.5
## The mouse must travel this far (window pixels, in all) to take the hints back from a pad.
const MOUSE_DEAD := 12.0

## Signals: a static class cannot have its own, so they live on one shared object.
class PadEvents:
	extends RefCounted
	signal hands_changed(pad: bool)
	signal connected(device: int)
	signal disconnected(device: int)

static var events := PadEvents.new()

## True once a pad was the last thing used.
static var pad_last := false
## The pad used last (Godot's device index), -1 before any.
static var pad_device := -1
## When the hands last changed: note()'s `now`, else the engine's ticks in seconds.
static var hands_at := -99.0
## >= 0: every family answer is this one.
static var forced_family := -1
## Tests: the pads that count as plugged in (empty: the real ones), and their names and GUIDs.
static var test_pads: Array[int] = []
static var test_names: Dictionary = {}
static var test_guids: Dictionary = {}

static var _mouse_drift := 0.0
static var _watching := false


## Back to nobody's hands and no fakes.
static func reset() -> void:
	pad_last = false
	pad_device = -1
	hands_at = -99.0
	forced_family = -1
	test_pads = []
	test_names = {}
	test_guids = {}
	_mouse_drift = 0.0


## Say whose hands are on the game: a pad's (true) or the keys', mouse's and touch's (false).
static func use(pad: bool, now: float = -1.0) -> void:
	_mouse_drift = 0.0
	if pad != pad_last:
		pad_last = pad
		hands_at = now if now >= 0.0 else Time.get_ticks_msec() / 1000.0
		events.hands_changed.emit(pad)


## Which hands an event says are on the game. `now`: the game's clock in seconds (< 0: the engine's ticks).
static func note(e: InputEvent, now: float = -1.0) -> void:
	if e is InputEventJoypadButton:
		if (e as InputEventJoypadButton).pressed:
			pad_device = e.device
			use(true, now)
	elif e is InputEventJoypadMotion:
		if absf((e as InputEventJoypadMotion).axis_value) >= STICK_DEAD:
			pad_device = e.device
			use(true, now)
	elif e is InputEventKey:
		var k := e as InputEventKey
		if k.pressed and not k.echo:
			use(false, now)
	elif e is InputEventMouseButton:
		if (e as InputEventMouseButton).pressed:
			use(false, now)
	elif e is InputEventScreenTouch:
		if (e as InputEventScreenTouch).pressed:
			use(false, now)
	elif e is InputEventMouseMotion:
		if pad_last:
			_mouse_drift += (e as InputEventMouseMotion).relative.length()
			if _mouse_drift >= MOUSE_DEAD:
				use(false, now)


## The pads plugged in now (Godot's device indices).
static func connected() -> Array[int]:
	if not test_pads.is_empty():
		return test_pads.duplicate()
	var out: Array[int] = []
	out.assign(Input.get_connected_joypads())
	return out


## A pad's name, as its driver gives it.
static func name_of_device(dev: int) -> String:
	return test_names.get(dev, Input.get_joy_name(dev))


## A pad's SDL GUID.
static func guid_of(dev: int) -> String:
	return test_guids.get(dev, Input.get_joy_guid(dev))


## Hot-plug: Input.joy_connection_changed re-sent as events.connected / events.disconnected. Once.
static func watch() -> void:
	if _watching:
		return
	_watching = true
	Input.joy_connection_changed.connect(_on_joy)


static func _on_joy(dev: int, on: bool) -> void:
	if on:
		events.connected.emit(dev)
	else:
		events.disconnected.emit(dev)


## The family from a pad's name. KEYBOARD for an empty name.
static func family_of_name(pad_name: String) -> int:
	var n := pad_name.to_lower()
	if n.contains("xbox") or n.contains("xinput"):
		return Family.XBOX     # first: Microsoft's own pad says "Xbox Wireless Controller", and Sony's says "Wireless Controller"
	if n.contains("dualsense") or n.contains("dualshock") or n.contains("playstation") or n.contains("wireless controller") \
			or n.contains("ps5") or n.contains("ps4"):
		return Family.PLAY_STATION
	if n.contains("pro controller") or n.contains("joy-con") or n.contains("nintendo") or n.contains("switch"):
		return Family.NINTENDO
	return Family.XBOX if n.length() > 0 else Family.KEYBOARD   # XInput and anything else: Xbox letters


## The family from an SDL GUID's maker (Sony, Nintendo). KEYBOARD when it says nothing.
static func family_of_guid(guid: String) -> int:
	if guid.length() < 12:
		return Family.KEYBOARD
	var vendor := (guid.substr(10, 2) + guid.substr(8, 2)).to_lower()
	if vendor == "054c":
		return Family.PLAY_STATION
	if vendor == "057e":
		return Family.NINTENDO
	return Family.KEYBOARD


## Pad `dev`'s own family: its name, then its GUID's maker; Xbox when neither says (or dev < 0).
static func family_of_device(dev: int) -> int:
	if forced_family >= 0:
		return forced_family
	if dev < 0:
		return Family.XBOX
	var f := family_of_name(name_of_device(dev))
	if f == Family.XBOX or f == Family.KEYBOARD:
		var g := family_of_guid(guid_of(dev))
		if g != Family.KEYBOARD:
			f = g
	return Family.XBOX if f == Family.KEYBOARD else f


## The family of the hands on the game: KEYBOARD unless a pad was used last; then forced_family, else
## the last pad's (or, if it has gone, the first one plugged in).
static func family_now() -> int:
	if not pad_last:
		return Family.KEYBOARD
	if forced_family >= 0:
		return forced_family
	var dev := pad_device
	var pads := connected()
	if not pads.has(dev) and not test_names.has(dev):
		dev = pads[0] if not pads.is_empty() else -1
	return family_of_device(dev)


## The family to draw a glyph in: `f`, or family_now() when f < 0; Xbox for KEYBOARD.
static func glyph_family(f: int = -1) -> int:
	if f < 0:
		f = family_now()
	return Family.XBOX if f == Family.KEYBOARD else f


## A face button's place (0 bottom, 1 right, 2 left, 3 top), -1 for any other token.
static func place(tok: String) -> int:
	return FACES.find(tok)


## What button `tok` is called on family `f`'s pad (f < 0: glyph_family()).
static func label(tok: String, f: int = -1) -> String:
	f = glyph_family(f)
	var p := place(tok)
	if p >= 0:
		if f == Family.PLAY_STATION:
			return ["Cross", "Circle", "Square", "Triangle"][p]
		if f == Family.NINTENDO:
			return ["B", "A", "Y", "X"][p]          # Nintendo's A is on the right
		return tok
	match tok:
		"LB": return "L1" if f == Family.PLAY_STATION else ("L" if f == Family.NINTENDO else "LB")
		"RB": return "R1" if f == Family.PLAY_STATION else ("R" if f == Family.NINTENDO else "RB")
		"LT": return "L2" if f == Family.PLAY_STATION else ("ZL" if f == Family.NINTENDO else "LT")
		"RT": return "R2" if f == Family.PLAY_STATION else ("ZR" if f == Family.NINTENDO else "RT")
		"START": return "Options" if f == Family.PLAY_STATION else ("+" if f == Family.NINTENDO else "Start")
		"BACK": return "Create" if f == Family.PLAY_STATION else ("Minus" if f == Family.NINTENDO else "View")
	return tok


## A Godot JoyButton (or LT / RT) as its token; "" for one with no glyph (the guide, paddles, misc).
static func token_of(button: int) -> String:
	match button:
		JOY_BUTTON_A: return "A"
		JOY_BUTTON_B: return "B"
		JOY_BUTTON_X: return "X"
		JOY_BUTTON_Y: return "Y"
		JOY_BUTTON_LEFT_SHOULDER: return "LB"
		JOY_BUTTON_RIGHT_SHOULDER: return "RB"
		LT: return "LT"
		RT: return "RT"
		JOY_BUTTON_LEFT_STICK: return "LS"
		JOY_BUTTON_RIGHT_STICK: return "RS"
		JOY_BUTTON_DPAD_UP, JOY_BUTTON_DPAD_DOWN, JOY_BUTTON_DPAD_LEFT, JOY_BUTTON_DPAD_RIGHT: return "DPAD"
		JOY_BUTTON_START: return "START"
		JOY_BUTTON_BACK: return "BACK"
	return ""
