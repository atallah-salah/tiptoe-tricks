using System.Collections.Generic;
using UnityEngine;

// Data-driven levels (same idea as stealth-top's level files, kept in code with a small builder). 1 unit ~ 1 m, y up.
public class RoomDef { public string name, floor; public Rect r; public bool outdoor; public RoomDef(string n, string f, float x, float y, float w, float h, bool o = false) { name = n; floor = f; r = new Rect(x, y, w, h); outdoor = o; } }
public class Opening { public Vector2 a; public float len; public bool vertical, front; public Opening(float x, float y, float len, bool vertical, bool front = false) { a = new Vector2(x, y); this.len = len; this.vertical = vertical; this.front = front; } }
public enum Fx { Gas, Sour, Sneeze, Sticky, Rage, Slip, Soak, Dye, Burn, Scare, Itch, Boom, Dog, Foam, Music }
public class PrankInfo { public string id, name, item, say; public Fx fx; public float setup; public int pts = 100; }
public static class Pranks
{
    public static readonly Dictionary<string, PrankInfo> All = new Dictionary<string, PrankInfo>();
    public static readonly Dictionary<string, string> ItemName = new Dictionary<string, string> {
        {"whoopee","Whoopee cushion"},{"mustard","Mustard"},{"pepper","Pepper"},{"glue","Super glue"},{"soap","Slippery soap"},{"clingfilm","Cling film"},
        {"dye","Blue dye"},{"hotsauce","Hot sauce"},{"spider","Rubber spider"},{"marbles","Marbles"},{"pinksock","Pink sock"},{"itch","Itching powder"},
        {"wrench","Wrench"},{"gnome","Garden gnome"},{"treats","Dog treats"},{"mouse","Toy mouse"},{"foam","Shaving foam"},{"tape","Duct tape"},
        {"record","Heavy metal record"},{"drumsticks","Drumsticks"},{"duck","Squeaky duck"},{"popper","Party popper"} };
    static void K(string id, string name, string item, Fx fx, float setup, string say) { All[id] = new PrankInfo { id = id, name = name, item = item, fx = fx, setup = setup, say = say }; }
    static Pranks()
    {
        K("whoopee", "Whoopee cushion", "whoopee", Fx.Gas, 1.4f, "PFFFRRRT!");
        K("mustard", "Mustard in the milk", "mustard", Fx.Sour, 1.5f, "BLEURGH!");
        K("pepper", "Pepper in the kettle", "pepper", Fx.Sneeze, 1.5f, "AH... CHOO!");
        K("glue", "Glue on the seat", "glue", Fx.Sticky, 1.8f, "I'M STUCK!");
        K("remote", "Pinch the remote batteries", null, Fx.Rage, 1.3f, "NOT AGAIN!");
        K("soap", "Soap on the bath mat", "soap", Fx.Slip, 1.3f, "WHOOAA!");
        K("clingfilm", "Cling film on the toilet", "clingfilm", Fx.Soak, 1.8f, "EWWW!");
        K("dye", "Blue dye in the shower", "dye", Fx.Dye, 1.8f, "I'M BLUE!");
        K("hotsauce", "Hot sauce toothpaste", "hotsauce", Fx.Burn, 1.5f, "HOT! HOT! HOT!");
        K("bbq", "Chilli-sauce sausages", "hotsauce", Fx.Burn, 1.5f, "MY MOUTH'S ON FIRE!");
        K("spider", "Spider in the bed", "spider", Fx.Scare, 1.3f, "AAAAAH!");
        K("alarm", "Alarm clock booby trap", null, Fx.Scare, 1.3f, "BRRRIIING!");
        K("marbles", "Marbles on the runner", "marbles", Fx.Slip, 1.5f, "WHOA-OA-OA!");
        K("pinksock", "Pink sock in the wash", "pinksock", Fx.Rage, 1.4f, "MY SHIRTS ARE PINK!");
        K("itch", "Itching powder in the dryer", "itch", Fx.Itch, 1.5f, "SO ITCHY!");
        K("mower", "Loosen the mower bolts", "wrench", Fx.Boom, 2.0f, "CLUNK! BANG!");
        K("sprinkler", "Sprinkler under the lounger", null, Fx.Soak, 1.5f, "SPLOOSH!");
        K("gnome", "Gnome in the flower bed", "gnome", Fx.Scare, 1.6f, "IT'S WATCHING ME!");
        K("treats", "Dog treats in his slippers", "treats", Fx.Dog, 1.3f, "BISCUIT, NO!");
        K("mouse", "Toy mouse in the cereal", "mouse", Fx.Scare, 1.4f, "EEEK! A MOUSE!");
        K("foam", "Shaving foam dinner", "foam", Fx.Foam, 1.6f, "BLECH! FOAM!");
        K("horn", "Tape down the car horn", "tape", Fx.Boom, 1.8f, "HOOONK!");
        K("record", "Swap his record", "record", Fx.Music, 1.4f, "HEAVY METAL?!");
        K("drums", "Drum kit wake-up call", "drumsticks", Fx.Scare, 1.6f, "BA-DUM-CRASH!");
        K("duck", "Squeaky duck in the bath", "duck", Fx.Scare, 1.2f, "QUAAACK!");
        K("clock", "Grandfather clock chime", null, Fx.Scare, 1.6f, "BONG! BONG! BONG!");
    }
}
public class PropDef
{
    public string id, art; public Vector2 p; public float rot, scale = 1; public bool solid = true;
    public string hide, give, prank, trig;  // hide label, item found here, prank id set here, prop whose routine step springs it (default: this one)
    public Vector2 use; public float useFace; public bool seat; public Vector2 seatPos; public float seatFace;
    public Vector2 Size { get { var s = Art.Size(art) * scale; bool r = Mathf.Abs(Mathf.DeltaAngle(rot, 90)) < 45 || Mathf.Abs(Mathf.DeltaAngle(rot, -90)) < 45; return r ? new Vector2(s.y, s.x) : s; } }
    public Rect R { get { var s = Size; return new Rect(p.x - s.x / 2, p.y - s.y / 2, s.x, s.y); } }
    public PropDef Give(string it) { give = it; return this; }
    public PropDef Prank(string id, string trigger = null) { prank = id; trig = trigger; return this; }
    public PropDef Hide(string label) { hide = label; return this; }
    public PropDef Soft() { solid = false; return this; }
    public PropDef Seat() { seat = true; seatPos = p; seatFace = rot - 90; return this; }
    public PropDef Use(float x, float y, float face) { use = new Vector2(x, y); useFace = face; return this; }
    // stand on one side of the prop's rectangle, facing it
    public PropDef Side(char s, float d = .38f)
    {
        var r = R;
        if (s == 'N') Use(p.x, r.yMax + d, -90); else if (s == 'S') Use(p.x, r.yMin - d, 90);
        else if (s == 'E') Use(r.xMax + d, p.y, 180); else Use(r.xMin - d, p.y, 0);
        return this;
    }
    public PropDef OnTop(float face = 90) { use = p; useFace = face; return this; }
}
public class Step { public string at, act; public float dur; public Step(string at, string act, float dur) { this.at = at; this.act = act; this.dur = dur; } }
public class LevelDef
{
    public string title, blurb; public int num; public List<RoomDef> rooms = new List<RoomDef>(); public List<Opening> doors = new List<Opening>(), windows = new List<Opening>();
    public List<PropDef> props = new List<PropDef>(); public List<Step> routine = new List<Step>(); public Vector2 start, dogPos; public bool dog, night; public float dogFace;
    public List<(Rect r, string floor)> patches = new List<(Rect, string)>();
    public float time = 150; public int need = 2;
    public Rect Bounds { get { var b = rooms[0].r; foreach (var r in rooms) { b.xMin = Mathf.Min(b.xMin, r.r.xMin); b.yMin = Mathf.Min(b.yMin, r.r.yMin); b.xMax = Mathf.Max(b.xMax, r.r.xMax); b.yMax = Mathf.Max(b.yMax, r.r.yMax); } return b; } }
    public PropDef P(string id) => props.Find(q => q.id == id);
    public Opening FrontDoor => doors.Find(d => d.front);
    public int PrankCount { get { int n = 0; foreach (var p in props) if (p.prank != null) n++; return n; } }

    // ---- builder
    int Room(string n, string f, float x, float y, float w, float h, bool outdoor = false) { rooms.Add(new RoomDef(n, f, x, y, w, h, outdoor)); return rooms.Count - 1; }
    void DoorV(float x, float y, float len = 1.1f) => doors.Add(new Opening(x, y, len, true));
    void DoorH(float x, float y, float len = 1.1f) => doors.Add(new Opening(x, y, len, false));
    void Front(float x, float y = 0, float len = 1.1f) { doors.Add(new Opening(x, y, len, false, true)); start = new Vector2(x + len / 2, y + .45f); }
    void WinH(float x, float y, float len) => windows.Add(new Opening(x, y, len, false));
    void WinV(float x, float y, float len) => windows.Add(new Opening(x, y, len, true));
    PropDef A(string id, string art, float x, float y, float rot = 0, float scale = 1)
    { var p = new PropDef { id = id, art = art, p = new Vector2(x, y), rot = rot, scale = scale }; props.Add(p); return p; }
    // flush against a wall of a room, back of the sprite to the wall, actor stands in front facing it
    PropDef W(int room, char side, float t, string id, string art, float scale = 1)
    {
        var r = rooms[room].r; var s = Art.Size(art) * scale; float depth = s.y, inset = .17f;
        Vector2 p; float rot;
        if (side == 'N') { p = new Vector2(r.xMin + t * r.width, r.yMax - inset - depth / 2); rot = 0; }
        else if (side == 'S') { p = new Vector2(r.xMin + t * r.width, r.yMin + inset + depth / 2); rot = 180; }
        else if (side == 'W') { p = new Vector2(r.xMin + inset + depth / 2, r.yMin + t * r.height); rot = 90; }
        else { p = new Vector2(r.xMax - inset - depth / 2, r.yMin + t * r.height); rot = -90; }
        var pd = A(id, art, p.x, p.y, rot, scale);
        return pd.Side(side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W');
    }
    void Dog(float x, float y, float face = 20) { A("dogbed", "dog_bed", x, y, 0, .85f).Soft(); dog = true; dogPos = new Vector2(x, y); dogFace = face; }
    void R(string at, string act, float dur) => routine.Add(new Step(at, act, dur));

    static List<LevelDef> _all; public static List<LevelDef> All => _all ?? (_all = Build());
    static List<LevelDef> Build()
    {
        var L = new List<LevelDef>();
        LevelDef l;
        // =========================================================== 1. Breakfast Ambush (kitchen + living room)
        l = new LevelDef { num = 1, title = "Breakfast Ambush", blurb = "Mr. Crabtree's morning: TV, tea and toast. Ruin at least two of them.", time = 150, need = 2 };
        { int k = l.Room("Kitchen", "tile_kitchen", 0, 0, 6, 5), lv = l.Room("Living Room", "wood", 6, 0, 7.5f, 5);
          l.DoorV(6, 1.9f, 1.15f); l.Front(7.0f);
          l.WinH(1.1f, 5, 1.5f); l.WinH(8.3f, 5, 1.8f); l.WinV(0, 2.2f, 1.3f); l.WinH(10.4f, 0, 1.6f); l.WinV(13.5f, 2.4f, 1.4f);
          l.A("rugk", "rug_runner", 2.2f, 3.35f, 0, .9f).Soft();
          l.A("sink", "counter_sink", 1.35f, 4.42f, 0, .9f).Use(1.35f, 3.55f, 90).Give("pepper");
          l.A("stove", "stove", 3.12f, 4.47f, 0, .9f).Use(3.12f, 3.6f, 90).Prank("pepper");
          l.A("toaster", "counter_toast", 4.28f, 4.47f, 0, .9f).Use(4.28f, 3.6f, 90).Give("glue");
          l.A("fridge", "fridge", 5.4f, 4.3f, 0, .95f).Use(5.0f, 3.25f, 60).Prank("mustard");
          l.A("table", "table_round", 2.3f, 1.75f);
          l.A("chair1", "chair", 2.3f, .78f, 180, .9f).Soft().Seat().Use(2.3f, .62f, 90).Prank("glue");
          l.P("chair1").seatPos = new Vector2(2.3f, .8f);
          l.A("chair2", "chair", 2.3f, 2.75f, 0, .9f); l.A("chair3", "chair", 1.15f, 1.75f, 90, .9f); l.A("chair4", "chair", 3.45f, 1.75f, -90, .9f);
          l.A("fig", "plant_fig", .55f, .55f).Hide("behind the fig");
          l.A("fig2", "plant_fig", 5.4f, .6f, 0, .85f);
          l.A("rug", "rug_round", 9.7f, 2.55f, 0, .95f).Soft();
          l.A("tv", "tv_console", 9.7f, 4.55f, 0, 1f).Use(9.7f, 3.7f, 90).Prank("remote");
          l.A("sofa", "sofa", 9.7f, .95f, 180, .95f).Hide("behind the sofa");
          l.A("coffee", "coffee_table", 9.7f, 2.5f, 0, .9f).Side('N').Give("mustard");
          l.A("armchair", "armchair", 12.55f, 3.1f, -90, .95f).Seat().Use(11.75f, 3.1f, 0).Prank("whoopee");
          l.A("bookshelf", "bookshelf", 13.15f, 1.15f, 0, .85f).Use(12.55f, 1.15f, 0).Give("whoopee");
          l.A("monstera", "plant_monstera", 7.0f, 4.35f).Hide("behind the monstera");
          l.A("lamp", "floor_lamp", 12.85f, 4.5f, 0, .9f).Soft();
          l.Dog(7.25f, 1.2f); l.start = new Vector2(7.55f, .45f);
          l.R("armchair", "sit", 9); l.R("fridge", "use", 3.5f); l.R("stove", "use", 6); l.R("toaster", "use", 4); l.R("chair1", "sit", 7); l.R("tv", "use", 3); }
        L.Add(l);
        // =========================================================== 2. Bubble Trouble (bedroom + bathroom)
        l = new LevelDef { num = 2, title = "Bubble Trouble", blurb = "Pamper night. Booby-trap his bedtime and bath routine.", time = 170, need = 2 };
        { int b = l.Room("Bedroom", "carpet_beige", 0, 0, 6, 5), ba = l.Room("Bathroom", "tile_bath", 6, 0, 4.5f, 5);
          l.Front(2.3f); l.DoorV(6, 1.3f);
          l.WinH(2.6f, 5, 1.6f); l.WinV(0, 3.9f, .9f); l.WinH(8.3f, 0, 1.0f); l.WinV(10.5f, 3.4f, 1.0f);
          l.W(b, 'N', .55f, "bed", "bed_double").Seat().Prank("spider");
          l.W(b, 'N', .26f, "nsclock", "nightstand_clock").Prank("alarm");
          l.W(b, 'N', .80f, "nsbook", "nightstand_book").Give("hotsauce");
          l.W(b, 'W', .75f, "wardrobe", "wardrobe").Hide("in the wardrobe");
          l.W(b, 'S', .78f, "dresser", "dresser").Give("spider");
          l.A("rugo", "rug_oval", 3.3f, 2.1f).Soft();
          l.W(b, 'W', .45f, "armchair", "armchair_mustard").Hide("behind the armchair");
          l.W(b, 'E', .65f, "hamper", "hamper").Give("dye");
          l.W(b, 'S', .12f, "fern", "fern").Give("clingfilm");
          l.W(ba, 'N', .62f, "tub", "bathtub");
          l.W(ba, 'N', .17f, "vanity", "vanity").Prank("hotsauce");
          l.W(ba, 'E', .5f, "toilet", "toilet").Seat().Prank("clingfilm");
          l.W(ba, 'S', .86f, "shower", "shower").Prank("dye");
          l.A("mat", "rug_bathmat", 8.79f, 3.05f).Soft().OnTop(90).Prank("soap");
          l.W(ba, 'S', .5f, "rail", "towel_rail").Give("soap");
          l.W(ba, 'W', .15f, "basket", "basket").Hide("behind the laundry basket");
          l.R("bed", "sit", 8); l.R("nsclock", "use", 3); l.R("vanity", "use", 5); l.R("toilet", "sit", 5); l.R("tub", "use", 6); l.R("mat", "use", 2.5f); l.R("shower", "use", 5); l.R("dresser", "use", 4); }
        L.Add(l);
        // =========================================================== 3. Movie Night (living, dining, kitchen)
        l = new LevelDef { num = 3, title = "Movie Night", blurb = "Film, snacks and dinner. Ruin at least three of them.", time = 210, need = 3 };
        { int lv = l.Room("Living Room", "wood", 0, 0, 6.5f, 5.5f), dn = l.Room("Dining Room", "wood_dark", 6.5f, 0, 5, 5.5f), k = l.Room("Kitchen", "tile_kitchen", 11.5f, 0, 5, 5.5f);
          l.Front(1.0f); l.DoorV(6.5f, 2.0f); l.DoorV(11.5f, 3.4f);
          l.WinH(2.4f, 5.5f, 1.8f); l.WinV(0, 2.6f, 1.3f); l.WinH(8.2f, 5.5f, 1.6f); l.WinH(8.5f, 0, 1.4f); l.WinV(16.5f, 1.5f, 1.2f); l.WinH(13.6f, 0, 1.0f);
          l.W(lv, 'N', .5f, "tv", "tv_console").Prank("remote");
          l.A("rug", "rug_round", 3.25f, 2.9f, 0, .85f).Soft();
          l.A("coffee", "coffee_table", 3.25f, 3.1f, 0, .85f);
          l.A("sofa", "sofa", 3.25f, 1.4f, 180, .9f).Seat().Side('N').Prank("whoopee");
          l.A("bookshelf", "bookshelf", .45f, 3.0f, 0, .85f).Side('E').Give("whoopee");
          l.W(lv, 'E', .85f, "armchair", "armchair").Hide("behind the armchair");
          l.W(lv, 'S', .82f, "monstera", "plant_monstera").Give("record");
          l.Dog(.85f, 4.7f);
          l.A("dtable", "dining_table", 9.0f, 3.15f, 90, .9f).Side('W').Prank("foam", "dchair");
          l.A("dchair", "dining_chair", 10.1f, 3.15f, -90).Seat().Side('E');
          l.A("dch3", "dining_chair", 9.0f, 4.58f, 0);
          l.W(dn, 'S', .5f, "sideboard", "sideboard").Prank("record");
          l.W(dn, 'N', .1f, "clock", "clock_grand").Hide("behind the grandfather clock");
          l.W(dn, 'E', .12f, "dfern", "fern").Give("mouse");
          l.W(k, 'N', .38f, "sink", "counter_sink", .9f).Give("pepper");
          l.W(k, 'N', .77f, "stove", "stove", .9f).Prank("pepper");
          l.W(k, 'E', .3f, "fridge", "fridge", .95f).Give("foam");
          l.W(k, 'S', .45f, "cereal", "counter_toast", .9f).Prank("mouse");
          l.A("ktable", "table_round", 13.6f, 2.6f, 0, .8f);
          l.W(k, 'S', .1f, "kfig", "plant_fig").Hide("behind the fig");
          l.R("stove", "use", 6); l.R("cereal", "use", 4); l.R("dchair", "sit", 8); l.R("sideboard", "use", 4); l.R("sofa", "sit", 9); l.R("tv", "use", 3); }
        L.Add(l);
        // =========================================================== 4. Laundry Day (kitchen, laundry, backyard)
        l = new LevelDef { num = 4, title = "Laundry Day", blurb = "Wash day and a lazy afternoon in the garden. Make it a soggy one.", time = 220, need = 3 };
        { int k = l.Room("Kitchen", "tile_kitchen", 0, 0, 6, 5), la = l.Room("Laundry", "tile_laundry", 6, 0, 4.5f, 5), y = l.Room("Backyard", "grass", 0, 5, 10.5f, 5.5f, true);
          l.Front(1.0f); l.DoorV(6, 1.3f); l.DoorH(1.6f, 5); l.DoorH(9.1f, 5, 1.0f);
          l.WinV(0, 2.0f, 1.0f); l.WinH(4.0f, 5, 1.2f); l.WinH(3.4f, 0, 1.4f); l.WinV(10.5f, 2.2f, 1.2f);
          l.patches.Add((new Rect(.2f, 5.2f, 6.2f, 2.2f), "paving"));
          l.W(k, 'W', .7f, "sink", "counter_sink", .9f).Give("itch");
          l.W(k, 'N', .58f, "stove", "stove", .9f);
          l.W(k, 'E', .85f, "fridge", "fridge", .95f).Prank("mustard");
          l.W(k, 'S', .62f, "toast", "counter_toast", .9f).Give("hotsauce");
          l.A("ktable", "table_round", 2.9f, 2.4f, 0, .8f);
          l.A("kfig", "plant_fig", 5.5f, .6f).Hide("behind the fig");
          l.W(la, 'N', .18f, "washer", "washer").Prank("pinksock");
          l.W(la, 'N', .36f, "dryer", "dryer").Prank("itch");
          l.W(la, 'N', .62f, "lshelf", "laundry_shelf").Give("pinksock");
          l.W(la, 'E', .3f, "ironing", "ironing");
          l.W(la, 'S', .3f, "rack", "drying_rack").Hide("behind the drying rack");
          l.W(la, 'E', .78f, "basket", "basket").Give("mustard");
          l.A("lounger", "lounger", 3.5f, 8.2f).Seat().Side('E');
          l.A("sprinkler", "sprinkler", 2.4f, 8.2f).Soft().Use(2.4f, 7.6f, 90).Prank("sprinkler", "lounger");
          l.A("bbq", "bbq", 7.0f, 7.2f).Side('S').Prank("bbq");
          l.A("parasol", "parasol", 5.7f, 9.1f);
          l.A("hedge", "hedge", 9.5f, 9.5f).Hide("behind the hedge");
          l.A("flowerbed", "flowerbed", 1.1f, 9.55f, 90);
          l.A("pool", "pool", 7.6f, 9.3f);
          l.R("washer", "use", 5); l.R("dryer", "use", 4); l.R("lounger", "sit", 9); l.R("bbq", "use", 6); l.R("fridge", "use", 3); l.R("ironing", "use", 5); }
        L.Add(l);
        // =========================================================== 5. Nap Attack (hallway, bedroom, bathroom, kids' room)
        l = new LevelDef { num = 5, title = "Nap Attack", blurb = "Afternoon nap, then a tidy-up. Biscuit guards the hallway.", time = 240, need = 4 };
        { int h = l.Room("Hallway", "wood_light", 0, 0, 12.5f, 2.2f), b = l.Room("Bedroom", "carpet_beige", 0, 2.2f, 4.5f, 4.6f), ba = l.Room("Bathroom", "tile_bath", 4.5f, 2.2f, 3.5f, 4.6f), kd = l.Room("Kids' Room", "carpet_blue", 8, 2.2f, 4.5f, 4.6f);
          l.Front(6.0f); l.DoorH(1.6f, 2.2f); l.DoorH(5.9f, 2.2f, 1.0f); l.DoorH(9.6f, 2.2f); l.DoorV(4.5f, 4.0f, 1.0f);
          l.WinH(1.4f, 6.8f, 1.5f); l.WinH(5.7f, 6.8f, 1.1f); l.WinH(9.6f, 6.8f, 1.5f); l.WinV(0, .6f, 1.0f); l.WinV(12.5f, .6f, 1.0f); l.WinV(0, 4.4f, 1.0f); l.WinV(12.5f, 4.4f, 1.2f);
          l.A("runner", "rug_hall", 3.1f, 1.55f, 90, .7f).Soft().Use(3.1f, 1.5f, -90).Prank("marbles", "console");
          l.W(h, 'S', .25f, "console", "console");
          l.W(h, 'S', .75f, "shoes", "shoe_rack").Give("treats");
          l.W(h, 'N', .36f, "clock", "clock_grand").Hide("behind the grandfather clock");
          l.A("coat", "coat_stand", .5f, .55f).Side('E').Give("clingfilm");
          l.Dog(11.6f, 1.0f, 160);
          l.W(b, 'N', .45f, "bed", "bed_double").Seat().Prank("spider");
          l.W(b, 'N', .88f, "nsclock", "nightstand_clock").Prank("alarm");
          l.W(b, 'W', .3f, "wardrobe", "wardrobe").Hide("in the wardrobe");
          l.A("slippers", "slippers", 3.3f, 4.0f).Soft().OnTop(-90).Prank("treats");
          l.W(b, 'S', .8f, "dresser", "dresser", .9f).Give("spider");
          l.W(b, 'W', .86f, "hamper", "hamper").Give("marbles");
          l.W(ba, 'N', .5f, "tub", "bathtub", .9f);
          l.W(ba, 'E', .45f, "toilet", "toilet").Seat().Prank("clingfilm");
          l.W(ba, 'W', .2f, "vanity", "vanity").Prank("hotsauce");
          l.W(ba, 'S', .85f, "basket", "basket").Hide("behind the laundry basket");
          l.W(kd, 'N', .25f, "kbed", "bed_kid");
          l.W(kd, 'N', .72f, "drums", "drums").Prank("drums", "toychest");
          l.W(kd, 'E', .45f, "toychest", "toychest");
          l.A("rugroad", "rug_road", 10.0f, 4.0f, 0, .8f).Soft();
          l.W(kd, 'S', .12f, "beanbag", "beanbag").Hide("behind the beanbag");
          l.A("blocks", "blocks", 10.7f, 3.1f).Soft();
          l.A("teddy", "teddy", 9.4f, 4.1f, 30).Soft().OnTop().Give("drumsticks");
          l.W(kd, 'S', .85f, "kdesk", "kids_desk").Give("hotsauce");
          l.R("bed", "sit", 10); l.R("nsclock", "use", 3); l.R("slippers", "use", 2.5f); l.R("toilet", "sit", 5); l.R("vanity", "use", 4); l.R("toychest", "use", 5); l.R("console", "use", 4); }
        L.Add(l);
        // =========================================================== 6. Garage Grumbles (garage, kitchen, laundry, living)
        l = new LevelDef { num = 6, title = "Garage Grumbles", blurb = "DIY Saturday. Sabotage the car, the mower and his comfy chair.", time = 260, need = 4 };
        { int g = l.Room("Garage", "concrete", 0, 0, 5.5f, 6), k = l.Room("Kitchen", "tile_kitchen", 5.5f, 0, 5, 3.4f), la = l.Room("Laundry", "tile_laundry", 5.5f, 3.4f, 5, 2.6f), lv = l.Room("Living Room", "wood", 10.5f, 0, 6, 6);
          l.Front(11.2f); l.DoorV(5.5f, 1.0f); l.DoorV(5.5f, 4.2f, 1.0f); l.DoorH(8.0f, 3.4f, 1.0f); l.DoorV(10.5f, 1.1f); l.DoorV(10.5f, 4.3f, 1.0f);
          l.WinV(0, 3.0f, 1.4f); l.WinH(1.2f, 6, 1.6f); l.WinH(7.0f, 6, 1.2f); l.WinH(13f, 6, 1.8f); l.WinV(16.5f, 2.4f, 1.4f); l.WinH(7.4f, 0, 1.3f); l.WinH(14.6f, 0, 1.2f);
          l.A("car", "car", 2.0f, 2.6f, 0, .9f).Side('E').Prank("horn");
          l.W(g, 'N', .6f, "bench", "workbench").Give("wrench");
          l.A("mower", "mower", 4.6f, .9f).Side('N').Prank("mower");
          l.A("bike", "bike", 1.2f, 5.4f, 90).Side('S').Hide("behind the bike");
          l.W(g, 'E', .52f, "gshelf", "laundry_shelf").Give("tape");
          l.W(k, 'S', .5f, "sink", "counter_sink", .85f).Give("pepper");
          l.W(k, 'N', .2f, "stove", "stove", .9f).Prank("pepper");
          l.W(k, 'N', .82f, "fridge", "fridge", .9f).Hide("beside the fridge");
          l.W(la, 'N', .2f, "washer", "washer").Prank("pinksock");
          l.W(la, 'N', .4f, "dryer", "dryer");
          l.W(la, 'N', .75f, "lshelf", "laundry_shelf").Give("pinksock");
          l.W(lv, 'N', .5f, "tv", "tv_console").Prank("remote");
          l.W(lv, 'E', .5f, "armchair", "armchair").Seat().Prank("whoopee");
          l.A("rug", "rug_round", 13.6f, 2.9f, 0, .85f).Soft();
          l.A("sofa", "sofa", 13.6f, 1.55f, 180, .9f).Hide("behind the sofa");
          l.A("bookshelf", "bookshelf", 16.05f, 1.2f, 0, .9f).Side('W').Give("whoopee");
          l.W(lv, 'N', .9f, "monstera", "plant_monstera").Hide("behind the monstera");
          l.Dog(11.3f, 3.2f, 0);
          l.R("bench", "use", 6); l.R("mower", "use", 5); l.R("car", "use", 4); l.R("armchair", "sit", 8); l.R("tv", "use", 3); l.R("stove", "use", 5); l.R("washer", "use", 4); }
        L.Add(l);
        // =========================================================== 7. Dinner Party Disaster (hallway, living, dining, kitchen)
        l = new LevelDef { num = 7, title = "Dinner Party Disaster", blurb = "He's cooking a fancy dinner for one. Make it unforgettable.", time = 270, need = 4 };
        { int h = l.Room("Hallway", "wood_light", 0, 0, 14, 2.2f), lv = l.Room("Living Room", "wood", 0, 2.2f, 5, 5), dn = l.Room("Dining Room", "wood_dark", 5, 2.2f, 4.5f, 5), k = l.Room("Kitchen", "tile_kitchen", 9.5f, 2.2f, 4.5f, 5);
          l.Front(6.4f); l.DoorH(3.6f, 2.2f, 1.0f); l.DoorH(6.6f, 2.2f, 1.0f); l.DoorH(11.0f, 2.2f); l.DoorV(5, 4.9f, 1.0f); l.DoorV(9.5f, 5.6f, 1.0f);
          l.WinH(1.6f, 7.2f, 1.6f); l.WinH(6.4f, 7.2f, 1.6f); l.WinH(11f, 7.2f, 1.4f); l.WinV(0, 4.4f, 1.2f); l.WinV(14, 4.4f, 1.2f); l.WinV(0, .6f, 1.0f); l.WinV(14, .6f, 1.0f); l.WinH(2.5f, 0, 1.2f); l.WinH(10f, 0, 1.2f);
          l.A("runner", "rug_hall", 3.64f, 1.5f, 90, .7f).Soft().Use(3.64f, 1.45f, -90).Prank("marbles", "console");
          l.W(h, 'S', .26f, "console", "console");
          l.W(h, 'N', .66f, "clock", "clock_grand").Prank("clock");
          l.W(h, 'S', .8f, "shoes", "shoe_rack").Give("marbles");
          l.A("coat", "coat_stand", 13.5f, 1.6f).Side('W').Hide("behind the coat stand");
          l.W(lv, 'N', .4f, "tv", "tv_console", .9f);
          l.W(lv, 'W', .5f, "armchair", "armchair").Seat().Prank("glue");
          l.A("sofa", "sofa", 2.3f, 3.3f, 180, .85f).Hide("behind the sofa");
          l.A("lamp", "floor_lamp", 4.5f, 6.7f).Side('S').Give("glue");
          l.W(lv, 'S', .1f, "lfern", "fern").Give("record");
          l.A("dtable", "dining_table", 7.0f, 4.7f, 0, .9f).Side('W').Prank("foam", "dchair");
          l.A("dchair", "dining_chair", 7.0f, 3.65f, 180).Seat().Side('S');
          l.A("dch2", "dining_chair", 6.4f, 5.95f, 0); l.A("dch3", "dining_chair", 7.6f, 5.95f, 0);
          l.W(dn, 'E', .2f, "sideboard", "sideboard").Prank("record");
          l.A("dfern", "fern", 9.1f, 6.7f).Hide("behind the fern");
          l.W(k, 'N', .4f, "sink", "counter_sink", .9f).Give("foam");
          l.W(k, 'N', .8f, "stove", "stove", .9f).Prank("pepper");
          l.W(k, 'E', .35f, "fridge", "fridge", .95f).Prank("mustard");
          l.W(k, 'W', .3f, "toast", "counter_toast", .9f).Give("pepper");
          l.W(k, 'S', .85f, "kfig", "plant_fig").Give("mustard");
          l.R("stove", "use", 6); l.R("fridge", "use", 3); l.R("dchair", "sit", 8); l.R("sideboard", "use", 4); l.R("armchair", "sit", 8); l.R("console", "use", 4); l.R("clock", "use", 3); }
        L.Add(l);
        // =========================================================== 8. Gnome Wars (garage, kitchen, living, bathroom, backyard)
        l = new LevelDef { num = 8, title = "Gnome Wars", blurb = "Garden day! Biscuit is out in the yard. Gnomes, sprinklers, sausages...", time = 300, need = 4 };
        { int g = l.Room("Garage", "concrete", 0, 0, 5, 5.5f), k = l.Room("Kitchen", "tile_kitchen", 5, 0, 5, 5.5f), lv = l.Room("Living Room", "wood", 10, 0, 5.5f, 5.5f), ba = l.Room("Bathroom", "tile_bath", 15.5f, 0, 3.5f, 5.5f), y = l.Room("Backyard", "grass", 0, 5.5f, 19, 5, true);
          l.Front(12.0f); l.DoorV(5, 1.4f); l.DoorV(10, 2.4f); l.DoorV(15.5f, 1.2f, 1.0f); l.DoorH(7.0f, 5.5f); l.DoorH(13.6f, 5.5f); l.DoorH(2.0f, 5.5f);
          l.WinV(0, 2.6f, 1.2f); l.WinH(6.3f, 0, 1.4f); l.WinH(16.6f, 0, 1.0f); l.WinV(19, 2.4f, 1.2f); l.WinH(11f, 5.5f, 1.2f);
          l.patches.Add((new Rect(5.6f, 5.7f, 9.6f, 1.7f), "paving"));
          l.A("car", "car", 1.9f, 2.6f, 0, .9f).Side('E').Prank("horn");
          l.A("mower", "mower", 4.3f, 4.6f).Side('S').Prank("mower");
          l.W(g, 'S', .75f, "bench", "workbench").Give("tape");
          l.A("bike", "bike", .55f, 4.6f).Side('E').Hide("behind the bike");
          l.W(k, 'S', .5f, "sink", "counter_sink", .9f).Give("gnome");
          l.W(k, 'N', .25f, "fridge", "fridge", .95f).Give("hotsauce");
          l.W(k, 'E', .75f, "stove", "stove", .9f);
          l.A("ktable", "table_round", 7.6f, 3.0f, 0, .8f);
          l.A("kfig", "plant_fig", 9.55f, .6f).Hide("behind the fig");
          l.W(lv, 'N', .2f, "armchair", "armchair").Seat().Prank("whoopee");
          l.A("sofa", "sofa", 12.9f, 2.2f, 180, .9f).Hide("behind the sofa");
          l.W(lv, 'S', .85f, "monstera", "plant_monstera").Give("whoopee");
          l.W(ba, 'N', .5f, "tub", "bathtub", .9f);
          l.W(ba, 'E', .3f, "toilet", "toilet").Seat().Prank("clingfilm");
          l.W(ba, 'W', .62f, "vanity", "vanity").Give("clingfilm");
          l.W(ba, 'S', .75f, "basket", "basket").Hide("behind the laundry basket");
          l.A("lounger", "lounger", 9.0f, 8.4f).Seat().Side('E');
          l.A("sprinkler", "sprinkler", 7.9f, 8.4f).Soft().Use(7.9f, 7.8f, 90).Prank("sprinkler", "lounger");
          l.A("bbq", "bbq", 12.5f, 7.4f).Side('S').Prank("bbq");
          l.A("flowerbed", "flowerbed", 4.0f, 8.6f, 90).Side('S').Prank("gnome");
          l.A("parasol", "parasol", 15.6f, 8.7f);
          l.A("pool", "pool", 6.0f, 9.2f);
          l.A("hedge", "hedge", 1.0f, 9.6f).Hide("behind the hedge"); l.A("hedge2", "hedge", 11.2f, 9.7f).Hide("behind the big hedge"); l.A("hedge3", "hedge", 18.2f, 6.5f);
          l.A("gnomedeco", "gnome", 17.2f, 9.8f).Soft();
          l.A("bench", "bench", 2.3f, 7.3f, 90).Side('S').Give("wrench");
          l.Dog(14.6f, 6.9f, 200);
          l.R("lounger", "sit", 8); l.R("flowerbed", "use", 5); l.R("bbq", "use", 6); l.R("fridge", "use", 3); l.R("mower", "use", 5); l.R("car", "use", 3); l.R("toilet", "sit", 5); l.R("armchair", "sit", 7); }
        L.Add(l);
        // =========================================================== 9. Midnight Snack (hallway, bedroom, bathroom, kids' room, kitchen) - night
        l = new LevelDef { num = 9, title = "Midnight Snack", blurb = "Lights out... except Crabtree can't sleep. Tiptoe!", time = 300, need = 4, night = true };
        { int h = l.Room("Hallway", "wood_light", 0, 0, 14, 2.2f), b = l.Room("Bedroom", "carpet_beige", 0, 2.2f, 5, 5), ba = l.Room("Bathroom", "tile_bath", 5, 2.2f, 3.5f, 5), kd = l.Room("Kids' Room", "carpet_blue", 8.5f, 2.2f, 5.5f, 5), k = l.Room("Kitchen", "tile_kitchen", 14, 0, 5, 7.2f);
          l.Front(6.2f); l.DoorH(1.4f, 2.2f); l.DoorH(6.6f, 2.2f, 1.0f); l.DoorH(10.2f, 2.2f); l.DoorV(14, .55f); l.DoorV(14, 4.4f, 1.0f);
          l.WinH(1.8f, 7.2f, 1.6f); l.WinH(6.2f, 7.2f, 1.0f); l.WinH(10.4f, 7.2f, 1.6f); l.WinH(15.6f, 7.2f, 1.6f); l.WinV(19, 3.0f, 1.4f); l.WinV(0, 4.2f, 1.2f); l.WinH(2.6f, 0, 1.2f); l.WinH(9.4f, 0, 1.4f); l.WinH(16f, 0, 1.2f);
          l.A("runner", "rug_hall", 3.8f, 1.5f, 90, .7f).Soft().Use(3.8f, 1.45f, -90).Prank("marbles", "console");
          l.W(h, 'S', .27f, "console", "console");
          l.W(h, 'N', .38f, "clock", "clock_grand").Hide("behind the grandfather clock");
          l.W(h, 'S', .75f, "shoes", "shoe_rack").Give("marbles");
          l.Dog(12.8f, 1.1f, 170);
          l.W(b, 'N', .5f, "bed", "bed_double").Seat().Prank("spider");
          l.W(b, 'N', .14f, "nsclock", "nightstand_clock").Prank("alarm");
          l.W(b, 'N', .84f, "nsbook", "nightstand_book").Give("spider");
          l.A("slippers", "slippers", 3.9f, 4.3f).Soft().OnTop(-90).Prank("treats");
          l.W(b, 'W', .3f, "wardrobe", "wardrobe").Hide("in the wardrobe");
          l.W(b, 'S', .75f, "dresser", "dresser", .9f).Give("treats");
          l.A("lamp", "floor_lamp", 4.55f, 5.9f).Soft();
          l.W(ba, 'N', .5f, "tub", "bathtub", .9f);
          l.W(ba, 'E', .5f, "toilet", "toilet").Seat();
          l.W(ba, 'W', .3f, "vanity", "vanity").Prank("hotsauce");
          l.W(ba, 'E', .12f, "basket", "basket").Hide("behind the laundry basket");
          l.W(kd, 'N', .2f, "kbed", "bed_kid");
          l.W(kd, 'N', .65f, "drums", "drums").Prank("drums", "toychest");
          l.W(kd, 'W', .5f, "toychest", "toychest");
          l.W(kd, 'S', .7f, "kdesk", "kids_desk").Give("hotsauce");
          l.A("rugroad", "rug_road", 11.0f, 4.4f, 0, .8f).Soft();
          l.A("teddy", "teddy", 11.6f, 4.0f, -20).Soft().OnTop().Give("drumsticks");
          l.W(kd, 'S', .08f, "beanbag", "beanbag").Hide("behind the beanbag");
          l.W(k, 'N', .45f, "sink", "counter_sink", .9f).Give("mouse");
          l.W(k, 'E', .6f, "fridge", "fridge", .95f).Prank("mustard");
          l.W(k, 'E', .25f, "cereal", "counter_toast", .9f).Prank("mouse");
          l.W(k, 'N', .88f, "stove", "stove", .9f);
          l.A("ktable", "table_round", 16.0f, 3.4f, 0, .85f);
          l.A("kfig", "plant_fig", 14.5f, 6.6f).Hide("behind the fig");
          l.W(k, 'S', .45f, "kshelf", "laundry_shelf").Give("mustard");
          l.R("bed", "sit", 9); l.R("slippers", "use", 2.5f); l.R("toilet", "sit", 4); l.R("vanity", "use", 3.5f); l.R("fridge", "use", 4); l.R("cereal", "use", 5); l.R("toychest", "use", 4); l.R("console", "use", 3); l.R("nsclock", "use", 3); }
        L.Add(l);
        // =========================================================== 10. Grand Finale (living, dining, kitchen, bedroom, bathroom)
        l = new LevelDef { num = 10, title = "Grand Finale", blurb = "The whole house, the whole day. Give the audience a show!", time = 360, need = 5 };
        { int lv = l.Room("Living Room", "wood", 0, 0, 6.5f, 5.5f), dn = l.Room("Dining Room", "wood_dark", 6.5f, 0, 5, 5.5f), k = l.Room("Kitchen", "tile_kitchen", 11.5f, 0, 5, 5.5f), b = l.Room("Bedroom", "carpet_beige", 0, 5.5f, 6.5f, 4.5f), ba = l.Room("Bathroom", "tile_bath", 6.5f, 5.5f, 4, 4.5f);
          l.Front(4.4f); l.DoorV(6.5f, 2.0f); l.DoorV(11.5f, 3.6f, 1.0f); l.DoorH(1.2f, 5.5f); l.DoorH(8.2f, 5.5f, 1.0f); l.DoorV(6.5f, 7.4f, 1.0f);
          l.WinV(0, 2.4f, 1.2f); l.WinH(1.6f, 0, 1.4f); l.WinH(8.5f, 0, 1.4f); l.WinH(13.4f, 0, 1.4f); l.WinV(16.5f, 2.4f, 1.2f); l.WinH(2.5f, 10, 1.6f); l.WinH(8f, 10, 1.0f); l.WinV(0, 7.4f, 1.0f); l.WinV(10.5f, 7.0f, 1.2f); l.WinH(13.4f, 5.5f, 1.4f);
          l.W(lv, 'N', .62f, "tv", "tv_console", .9f).Prank("remote");
          l.A("rug", "rug_round", 4.0f, 2.7f, 0, .8f).Soft();
          l.A("sofa", "sofa", 4.0f, 1.9f, 180, .9f).Seat().Side('N').Prank("whoopee");
          l.A("bookshelf", "bookshelf", .45f, 2.6f, 0, .85f).Side('E').Give("whoopee");
          l.A("monstera", "plant_monstera", 5.95f, 4.85f).Hide("behind the monstera");
          l.Dog(1.3f, .75f, 30);
          l.A("dtable", "dining_table", 9.0f, 3.2f, 90, .9f).Side('W').Prank("foam", "dchair");
          l.A("dchair", "dining_chair", 10.1f, 3.2f, -90).Seat().Side('E');
          l.W(dn, 'S', .5f, "sideboard", "sideboard").Prank("record");
          l.A("dfern", "fern", 7.0f, 5.05f).Hide("behind the fern");
          l.W(k, 'N', .38f, "sink", "counter_sink", .9f).Give("foam");
          l.W(k, 'N', .77f, "stove", "stove", .9f).Prank("pepper");
          l.W(k, 'E', .3f, "fridge", "fridge", .95f).Prank("mustard");
          l.W(k, 'S', .4f, "toast", "counter_toast", .9f).Give("pepper");
          l.W(k, 'S', .7f, "kfig", "plant_fig").Give("mustard");
          l.A("kplant", "plant_monstera", 12.1f, .7f, 0, .8f).Hide("behind the plant");
          l.W(b, 'N', .5f, "bed", "bed_double").Seat().Prank("spider");
          l.W(b, 'N', .25f, "nsclock", "nightstand_clock").Give("record");
          l.W(b, 'N', .75f, "nsbook", "nightstand_book").Give("spider");
          l.A("slippers", "slippers", 5.0f, 7.0f).Soft().OnTop(-90).Prank("treats");
          l.W(b, 'W', .4f, "wardrobe", "wardrobe").Hide("in the wardrobe");
          l.W(b, 'S', .7f, "dresser", "dresser", .9f).Give("treats");
          l.W(ba, 'N', .55f, "tub", "bathtub", .9f);
          l.W(ba, 'E', .45f, "toilet", "toilet").Seat().Prank("clingfilm");
          l.W(ba, 'S', .85f, "shower", "shower").Prank("dye");
          l.W(ba, 'N', .15f, "vanity", "vanity").Give("clingfilm");
          l.W(ba, 'S', .12f, "basket", "basket").Give("dye");
          l.R("stove", "use", 5); l.R("fridge", "use", 3); l.R("dchair", "sit", 7); l.R("sideboard", "use", 4);
          l.R("toilet", "sit", 4); l.R("shower", "use", 5); l.R("bed", "sit", 8); l.R("slippers", "use", 2.5f); l.R("sofa", "sit", 8); l.R("tv", "use", 3); }
        L.Add(l);
        return L;
    }
}
