class_name GamepadGlyph
extends RefCounted
## GamepadGlyph: a controller's buttons drawn as pixel art, and hints written with {TOKEN}s.
##
##   GamepadGlyph.paint(tok, at, painter)         one glyph, top left at `at`; returns its rect
##   GamepadGlyph.size_of(tok, family, cell)      its size at `cell` canvas pixels a cell
##   GamepadGlyph.fit_cell(tok, size, family)     the largest whole cell that fits `size`
##   GamepadGlyph.is_token("{A}")                 a word that is a token
##   GamepadGlyph.words(text, family)             "Press {A}" said as words: "Press A", "Press Cross"
##   GamepadGlyph.special(text, icons)            does `text` hold a token (or one of the game's icon words)?
##   GamepadGlyph.pieces(text, icons)             a one-line hint split into words, tokens and icons
##   GamepadGlyph.lay(text, x, hooks, icons)      lay a hint out on one line from x, the game drawing each piece
##
## What stays in a game: its fonts and its canvas (the PAINTER), its colours (the PALETTE), its own
## icon words (an arrow, a key cap), and anything it records about what was drawn.
##
## ── THE ART ────────────────────────────────────────────────────────────────────────────
##
## Each glyph is a small grid, a character a cell: o the outline, # the face, h its lit cell, s its
## shaded foot, l the cap (a stick's top, a line or mark on it), . nothing. At cell 2 a cell is one
## art pixel of a game drawn at two canvas pixels an art pixel; `snap` (2) puts the glyph on that
## grid. A held glyph sits one cell lower with its face lit, as a pressed key cap does. No picture is
## borrowed from anyone and no maker's logo is drawn: an Xbox pad's letters in their colours (A
## green, B red, X blue, Y yellow), LB/LT, the menu and View buttons; a PlayStation pad's cross,
## circle, square and triangle in their colours on dark buttons, L1/L2, Options and Create; a
## Nintendo pad's letters where Nintendo puts them (GamepadKind.label: the bottom button says B), L/ZL,
## + and Minus. Every family is GamepadKind.Family; `family` < 0 means GamepadKind.glyph_family().
##
## ── THE PAINTER AND THE PALETTE ────────────────────────────────────────────────────────
##
## A painter is {"fill": func(rect: Rect2, colour: Color), "label": func(box: Rect2, text: String,
## ink: Color)}: the game's own rect and its own centred caption type. fill is called once per run of
## one colour along a row, top to bottom, so two games drawing the same glyph draw the same rects.
## A palette is PALETTE with any keys replaced: outline, body, cap, a, b, x, y (Xbox's faces), cross,
## circle, square, triangle (PlayStation's marks), light (letters on a dark face), dark (letters on
## yellow and on a stick's pale cap).
##
## ── TOKEN TEXT ─────────────────────────────────────────────────────────────────────────
##
## Hints are words with tokens for the buttons ("Press {A}", "{LS} or {DPAD}"; the tokens are
## GamepadKind.TOKENS). A single line draws them as glyphs (lay); text that wraps says them as words
## (words: "{LS}" is "the left stick", "{A}" the family's own name for the bottom button). A token
## may carry trailing punctuation ("{A}."), which sits right after the glyph, not a word's gap away.
## `icons` are a game's own drawn words (an arrow, "↓"): lay hands them to hooks.icon.

const Family = GamepadKind.Family

const PALETTE := {
	"outline": Color("#3A2A24"),
	"body": Color("#57534E"),       # a stick, a bumper, the D-pad: the pad's own dark grey
	"cap": Color("#C9C3B5"),        # a stick's cap, Start's lines
	"a": Color("#3F9541"),
	"b": Color("#C0443A"),
	"x": Color("#3B74C2"),
	"y": Color("#E3B23C"),
	"cross": Color("#8DB2EE"),      # the PlayStation family's shapes, each in its colour on a dark button
	"circle": Color("#EE7A72"),
	"square": Color("#E9A2D4"),
	"triangle": Color("#5FCDB0"),
	"light": Color("#FFF8E6"),
	"dark": Color("#3A2A24"),
}

const ROUND := [
	"..ooooo..",
	".oh####o.",
	"oh######o",
	"o#######o",
	"o#######o",
	"o#######o",
	"o#######o",
	".ossssso.",
	"..ooooo..",
]
const BUMPER := [
	"..ooooooooo..",
	".oh########o.",
	"oh##########o",
	"o###########o",
	"o###########o",
	"o###########o",
	"ossssssssssso",
	"ooooooooooooo",
]
const TRIGGER := [
	"...ooooo...",
	".oohh###oo.",
	"oh#######o.",
	"o########o.",
	"o#########o",
	"o#########o",
	"o#########o",
	"ossssssssso",
	"ooooooooooo",
]
const STICK := [
	"..ooooo..",
	".o#####o.",
	"o##lll##o",
	"o#lllll#o",
	"o#lllll#o",
	"o#lllll#o",
	"o##lll##o",
	".ossssso.",
	"..ooooo..",
]
const DPAD := [
	"..ooooo..",
	"..oh##o..",
	"oooh##ooo",
	"oh######o",
	"o###l###o",
	"o#######o",
	"ooo###ooo",
	"..ossso..",
	"..ooooo..",
]
const START := [
	"..ooooo..",
	".o#####o.",
	"o#######o",
	"o#lllll#o",
	"o#######o",
	"o#lllll#o",
	"o#######o",
	".ossssso.",
	"..ooooo..",
]
## PlayStation's Options: an upright pill with three lines, not Xbox's round menu button.
const OPTIONS := [
	"..ooooo..",
	".oh###oo.",
	".o#lll#o.",
	".o#####o.",
	".o#lll#o.",
	".o#####o.",
	".o#lll#o.",
	".osssso..",
	"..ooooo..",
]
## Nintendo's +.
const PLUS := [
	"..ooooo..",
	".o#####o.",
	"o###l###o",
	"o###l###o",
	"o#lllll#o",
	"o###l###o",
	"o###l###o",
	".ossssso.",
	"..ooooo..",
]
## Xbox's View: two squares, one over the other.
const VIEW := [
	"..ooooo..",
	".o#####o.",
	"o#lll###o",
	"o#l#lll#o",
	"o#lll#l#o",
	"o###lll#o",
	"o#######o",
	".ossssso.",
	"..ooooo..",
]
## PlayStation's Create: a small pill with three upright strokes.
const CREATE := [
	"..ooooo..",
	".oh###oo.",
	".o#####o.",
	".ol#l#lo.",
	".ol#l#lo.",
	".o#####o.",
	".o#####o.",
	".ossssso.",
	"..ooooo..",
]
## Nintendo's −.
const MINUS := [
	"..ooooo..",
	".o#####o.",
	"o#######o",
	"o#######o",
	"o#lllll#o",
	"o#######o",
	"o#######o",
	".ossssso.",
	"..ooooo..",
]
# The PlayStation marks, five cells high, put in the middle of a ROUND button (the triangle seven wide: at five it read as a bell).
const MARK_CROSS := ["l...l", ".l.l.", "..l..", ".l.l.", "l...l"]
const MARK_CIRCLE := [".lll.", "l...l", "l...l", "l...l", ".lll."]
const MARK_SQUARE := ["lllll", "l...l", "l...l", "l...l", "lllll"]
const MARK_TRIANGLE := ["...l...", "..l.l..", ".l...l.", "l.....l", "lllllll"]

## A token's spoken form for words(), where it is not the family's label.
const SAID := {"LS": "the left stick", "RS": "the right stick", "DPAD": "the D-pad"}


static func is_token(word: String) -> bool:
	return word.length() > 2 and word.begins_with("{") and word.ends_with("}") and GamepadKind.TOKENS.has(word.substr(1, word.length() - 2))


## The grid `tok` is drawn from on family `family`'s pad.
static func shape(tok: String, family: int = -1) -> Array:
	match tok:
		"LB", "RB": return BUMPER
		"LT", "RT": return TRIGGER
		"LS", "RS": return STICK
		"DPAD": return DPAD
		"START":
			var f := GamepadKind.glyph_family(family)
			return OPTIONS if f == Family.PLAY_STATION else (PLUS if f == Family.NINTENDO else START)
		"BACK":
			var f := GamepadKind.glyph_family(family)
			return CREATE if f == Family.PLAY_STATION else (MINUS if f == Family.NINTENDO else VIEW)
	return ROUND


## The face colour: Xbox's face buttons in their own colours; every other button, and PlayStation's and
## Nintendo's dark face buttons (the mark or letter carries the colour), the body grey.
static func face(tok: String, family: int = -1, pal: Dictionary = PALETTE) -> Color:
	var p := GamepadKind.place(tok)
	if p < 0 or GamepadKind.glyph_family(family) != Family.XBOX:
		return pal["body"]
	return pal[["a", "b", "x", "y"][p]]


## The PlayStation mark on a face button and its colour: [rows, colour], or [] for none.
static func mark(tok: String, family: int = -1, pal: Dictionary = PALETTE) -> Array:
	var p := GamepadKind.place(tok)
	if p < 0 or GamepadKind.glyph_family(family) != Family.PLAY_STATION:
		return []
	return [[MARK_CROSS, pal["cross"]], [MARK_CIRCLE, pal["circle"]], [MARK_SQUARE, pal["square"]], [MARK_TRIANGLE, pal["triangle"]]][p]


## The letters on it and their ink: [text, colour]. Light on the dark faces, dark on Xbox's yellow Y and on a
## stick's pale cap; none on a PlayStation face button (its mark is drawn), the D-pad, Start or Back.
static func letter(tok: String, family: int = -1, pal: Dictionary = PALETTE) -> Array:
	var f := GamepadKind.glyph_family(family)
	var p := GamepadKind.place(tok)
	if p >= 0:
		if f == Family.PLAY_STATION:
			return ["", pal["light"]]
		return [GamepadKind.label(tok, f), pal["dark"] if f == Family.XBOX and tok == "Y" else pal["light"]]
	match tok:
		"LB", "RB", "LT", "RT": return [GamepadKind.label(tok, f), pal["light"]]
		"LS": return ["L", pal["dark"]]
		"RS": return ["R", pal["dark"]]
	return ["", pal["light"]]


## Its size at `cell` canvas pixels a cell (2: one art pixel).
static func size_of(tok: String, family: int = -1, cell: float = 2.0) -> Vector2:
	var s := shape(tok, family)
	return Vector2(String(s[0]).length(), s.size()) * cell


## The largest whole cell (a multiple of `snap`, at least `snap`) at which `tok` fits in `size`.
static func fit_cell(tok: String, size: Vector2, family: int = -1, snap: float = 2.0) -> float:
	var n := size_of(tok, family, 1.0)
	return maxf(snap, floorf(minf(size.x / n.x, size.y / n.y) / snap) * snap)


static func _rows(rows: Array, at: Vector2, cell: float, cols: Dictionary, fill: Callable) -> void:
	for y in rows.size():
		var row: String = rows[y]
		var x := 0
		while x < row.length():
			var ch := row[x]
			if not cols.has(ch):
				x += 1
				continue
			var run := 1                    # a run of one colour is one rect
			while x + run < row.length() and row[x + run] == ch:
				run += 1
			fill.call(Rect2(at.x + x * cell, at.y + y * cell, run * cell, cell), cols[ch])
			x += run


## The glyph with its top left at `at` (snapped to `snap`), through `painter` (see the header). `held`: pressed
## in, one cell lower and its face lit. Returns the rect it covers.
static func paint(tok: String, at: Vector2, painter: Dictionary, cell: float = 2.0, held: bool = false, family: int = -1,
		pal: Dictionary = PALETTE, snap: float = 2.0) -> Rect2:
	var f := GamepadKind.glyph_family(family)
	var s := shape(tok, f)
	var fc := face(tok, f, pal)
	if held:
		fc = fc.lightened(0.25)
		at.y += cell
	at = (at / snap).round() * snap
	var fill: Callable = painter["fill"]
	_rows(s, at, cell, {"o": pal["outline"], "#": fc, "h": fc.lightened(0.3), "s": fc.darkened(0.3), "l": pal["cap"]}, fill)
	var r := Rect2(at, size_of(tok, f, cell))
	var mk := mark(tok, f, pal)
	if not mk.is_empty():
		var mw := String(mk[0][0]).length()
		_rows(mk[0], at + Vector2(floorf((9 - mw) * 0.5), 1.0) * cell, cell, {"l": mk[1]}, fill)   # mid-face, above its foot
	var lt: Array = letter(tok, f, pal)
	if lt[0] != "" and painter.has("label"):
		# On the face, above its shaded foot: the middle of the rows between the outlines.
		var box := Rect2(r.position.x, r.position.y + cell, r.size.x, r.size.y - cell * 3.0)
		(painter["label"] as Callable).call(box, lt[0], lt[1])
	return r


## A hint's tokens as words, for text that wraps, in family `family`'s names.
static func words(text: String, family: int = -1) -> String:
	var f := GamepadKind.glyph_family(family)
	for tok: String in SAID:
		text = text.replace("{%s}" % tok, SAID[tok])
	for tok: String in GamepadKind.TOKENS:
		if not SAID.has(tok):
			text = text.replace("{%s}" % tok, GamepadKind.label(tok, f))
	return text


## Whether `text` holds anything drawn rather than set: a token, or one of `icons`.
static func special(text: String, icons: Array = []) -> bool:
	if text.contains("{"):
		return true
	for a: String in icons:
		if text.contains(a):
			return true
	return false


## A one-line hint as pieces, in order: {"words": "Press"} (stripped, never empty), {"token": "A", "tail": "."},
## {"icon": "↓", "tail": ""}. A token's or icon's trailing . , : is its tail.
static func pieces(text: String, icons: Array = []) -> Array[Dictionary]:
	var out: Array[Dictionary] = []
	var plain := ""
	for raw: String in text.split(" "):
		var tail := ""
		var word := raw
		while word.length() > 1 and word[-1] in [".", ",", ":"]:
			tail = word[-1] + tail
			word = word.substr(0, word.length() - 1)
		var kind := "icon" if icons.has(word) else ("token" if is_token(word) else "")
		if kind == "":
			plain = (plain + " " + raw) if not plain.is_empty() else raw
			continue
		if not plain.strip_edges().is_empty():
			out.append({"words": plain.strip_edges()})
		plain = ""
		out.append({kind: word.substr(1, word.length() - 2) if kind == "token" else word, "tail": tail})
	if not plain.strip_edges().is_empty():
		out.append({"words": plain.strip_edges()})
	return out


## Lay `text` out on one line from `x`, `gap` between pieces, and return the x it ends at. Each hook is called at
## the x its piece starts and returns the width it took (drawing it, or only measuring it):
##   hooks.words(text, x) -> float      a run of words
##   hooks.token(tok, x) -> float       a glyph (size_of(tok).x when it draws one at cell 2)
##   hooks.icon(word, x) -> float       one of `icons` (optional)
##   hooks.tail(text, x) -> float       punctuation right after a glyph, at its end + 1
static func lay(text: String, x: float, hooks: Dictionary, icons: Array = [], gap: float = 4.0) -> float:
	var x0 := x
	for p: Dictionary in pieces(text, icons):
		if p.has("words"):
			x = x + float(hooks["words"].call(p["words"], x)) + gap
			continue
		if p.has("token"):
			x += float(hooks["token"].call(p["token"], x))
		else:
			x += float(hooks["icon"].call(p["icon"], x))
		var tail: String = p["tail"]
		if tail != "":
			x += float(hooks["tail"].call(tail, x + 1.0)) + 1.0
		x += gap
	return x - gap if x > x0 else x
