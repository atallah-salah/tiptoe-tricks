using System.Collections.Generic;
using UnityEngine;

// Data-driven levels (like stealth-top's level files, kept in code for now). 1 unit ~ 1 m, house origin bottom-left.
public class RoomDef { public string name, floor; public Rect r; public RoomDef(string n, string f, float x, float y, float w, float h) { name = n; floor = f; r = new Rect(x, y, w, h); } }
public class Opening { public Vector2 a; public float len; public bool vertical, front; public Opening(float x, float y, float len, bool vertical, bool front = false) { a = new Vector2(x, y); this.len = len; this.vertical = vertical; this.front = front; } }
public class PropDef
{
    public string id, art; public Vector2 p; public float rot, scale = 1; public bool solid = true, floorLayer;
    public string hide;      // hide spot label ("behind the sofa")
    public string give;      // item found here
    public string prank;     // prank id usable here
    public Vector2 use;      // where an actor stands to use it (world)
    public float useFace;    // heading while using
}
public class Step { public string at, act; public float dur; public Step(string at, string act, float dur) { this.at = at; this.act = act; this.dur = dur; } }
public class LevelDef
{
    public string title, blurb; public int num; public List<RoomDef> rooms = new List<RoomDef>(); public List<Opening> doors = new List<Opening>(), windows = new List<Opening>();
    public List<PropDef> props = new List<PropDef>(); public List<Step> routine = new List<Step>(); public Vector2 start, dogPos; public bool dog; public float dogFace;
    public float time = 150; public int need = 2;
    public Rect Bounds { get { var b = rooms[0].r; foreach (var r in rooms) { b.xMin = Mathf.Min(b.xMin, r.r.xMin); b.yMin = Mathf.Min(b.yMin, r.r.yMin); b.xMax = Mathf.Max(b.xMax, r.r.xMax); b.yMax = Mathf.Max(b.yMax, r.r.yMax); } return b; } }
    public PropDef P(string id) => props.Find(q => q.id == id);
    PropDef Add(string id, string art, float x, float y, float rot = 0, float scale = 1)
    { var p = new PropDef { id = id, art = art, p = new Vector2(x, y), rot = rot, scale = scale }; props.Add(p); return p; }

    public static List<LevelDef> All = Build();
    static List<LevelDef> Build()
    {
        var L = new List<LevelDef>();
        // ---------------- Level 1: Breakfast Ambush (kitchen + living room)
        var a = new LevelDef { num = 1, title = "Breakfast Ambush", blurb = "Mr. Crabtree's morning: TV, tea, toast. Ruin all three.", time = 150, need = 2 };
        a.rooms.Add(new RoomDef("Kitchen", "tile_kitchen", 0, 0, 6, 5));
        a.rooms.Add(new RoomDef("Living Room", "wood", 6, 0, 7.5f, 5));
        a.doors.Add(new Opening(6, 1.9f, 1.15f, true));
        a.doors.Add(new Opening(7.0f, 0, 1.1f, false, true));     // front door
        a.windows.Add(new Opening(1.1f, 5, 1.5f, false)); a.windows.Add(new Opening(8.3f, 5, 1.8f, false)); a.windows.Add(new Opening(0, 2.2f, 1.3f, true));
        a.windows.Add(new Opening(10.4f, 0, 1.6f, false)); a.windows.Add(new Opening(13.5f, 2.4f, 1.4f, true));
        // kitchen
        a.Add("rugk", "rug_runner", 2.2f, 3.35f, 0, .9f).solid = false;
        var sink = a.Add("sink", "counter_sink", 1.35f, 4.42f, 0, .9f); sink.use = new Vector2(1.35f, 3.55f); sink.useFace = 90; sink.give = "soap";
        var stove = a.Add("stove", "stove", 3.12f, 4.47f, 0, .9f); stove.use = new Vector2(3.12f, 3.6f); stove.useFace = 90; stove.prank = "pepper";
        var toast = a.Add("toaster", "counter_toast", 4.28f, 4.47f, 0, .9f); toast.use = new Vector2(4.28f, 3.6f); toast.useFace = 90; toast.give = "glue";
        var fr = a.Add("fridge", "fridge", 5.4f, 4.3f, 0, .95f); fr.use = new Vector2(5.0f, 3.25f); fr.useFace = 60; fr.prank = "mustard";
        var tb = a.Add("table", "table_round", 2.3f, 1.75f); tb.use = new Vector2(2.3f, .7f); tb.useFace = 90;
        a.Add("chair1", "chair", 2.3f, .78f, 180, .9f).prank = "glue_chair"; a.Add("chair2", "chair", 2.3f, 2.75f, 0, .9f); a.Add("chair3", "chair", 1.15f, 1.75f, 90, .9f); a.Add("chair4", "chair", 3.45f, 1.75f, -90, .9f);
        a.P("chair1").use = new Vector2(2.3f, .78f); a.P("chair1").useFace = 90; a.P("chair1").solid = false;
        a.Add("fig", "plant_fig", .55f, .55f).hide = "behind the fig";
        a.Add("fig2", "plant_fig", 5.4f, .6f, 0, .85f);
        // living room
        a.Add("rug", "rug_round", 9.7f, 2.55f, 0, .95f).solid = false;
        var tv = a.Add("tv", "tv_console", 9.7f, 4.55f, 0, 1f); tv.use = new Vector2(9.7f, 3.7f); tv.useFace = 90; tv.prank = "remote";
        var sofa = a.Add("sofa", "sofa", 9.7f, .95f, 180, .95f); sofa.hide = "behind the sofa";
        a.Add("coffee", "coffee_table", 9.7f, 2.5f, 0, .9f);
        var arm = a.Add("armchair", "armchair", 12.55f, 3.1f, -90, .95f); arm.use = new Vector2(12.45f, 3.1f); arm.useFace = 180; arm.prank = "whoopee"; arm.solid = false;
        var bs = a.Add("bookshelf", "bookshelf", 13.15f, 1.15f, 0, .85f); bs.give = "whoopee";
        a.Add("monstera", "plant_monstera", 7.0f, 4.35f).hide = "behind the monstera";
        a.Add("lamp", "floor_lamp", 12.85f, 4.5f, 0, .9f);
        a.Add("dogbed", "dog_bed", 7.25f, 1.2f, 0, .85f).solid = false;
        a.dog = true; a.dogPos = new Vector2(7.25f, 1.2f); a.dogFace = 20;
        a.start = new Vector2(7.55f, .45f);
        a.routine.Add(new Step("armchair", "sit", 9)); a.routine.Add(new Step("fridge", "use", 3.5f)); a.routine.Add(new Step("stove", "use", 6));
        a.routine.Add(new Step("toaster", "use", 4)); a.routine.Add(new Step("chair1", "sit", 7)); a.routine.Add(new Step("tv", "use", 3));
        L.Add(a);
        return L;
    }
}
