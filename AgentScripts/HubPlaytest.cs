using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEditor;

// Hand play-through for the hub re-lay (Idea's PR #4 follow-up 4), driven by script: the REAL elf (ElfController +
// its CharacterController) walks the house in Play mode on injected W / Space key presses, turned toward each waypoint.
// Run in Play mode from Workshop.unity (HubLoader must bring Env_Hub in on its own):
//   unity command script run --file AgentScripts/HubPlaytest.cs --entry HubPlaytest.Start
//   unity command script run --file AgentScripts/HubPlaytest.cs --entry HubPlaytest.Result   (when it says done)
public static class HubPlaytest
{
    // world coords; hub-local + (0, 0, 8.13). Kind: go = must arrive, block = must NOT pass (rail, gate, sofa), jump = block while jumping.
    enum Kind { Go, Block, Jump }
    static readonly (string label, Vector3 p, Kind k)[] Legs =
    {
        ("bench B2 -> arch (into the hub)",        new Vector3(-0.6f, 0, -6.0f), Kind.Go),
        ("arch -> west stair foot",                new Vector3(-9.0f, 0, -6.3f), Kind.Go),
        ("west stair up to the gallery",           new Vector3(-9.0f, 5, -15.6f), Kind.Go),
        ("gallery W -> SW",                        new Vector3(-10.0f, 5, -21.0f), Kind.Go),
        ("gallery S west",                         new Vector3(-5.0f, 5, -25.0f), Kind.Go),
        ("push into the S gallery rail",           new Vector3(-5.0f, 5, -20.5f), Kind.Block),
        ("jump at the S gallery rail",             new Vector3(-5.0f, 5, -20.5f), Kind.Jump),
        ("back from the rail",                     new Vector3(-5.0f, 5, -25.0f), Kind.Go),
        ("gallery S east",                         new Vector3(6.0f, 5, -25.0f), Kind.Go),
        ("gallery E",                              new Vector3(11.0f, 5, -14.0f), Kind.Go),
        ("walkway to the slide mouth",             new Vector3(11.0f, 5, -7.7f), Kind.Go),
        ("push into the slide gate",               new Vector3(6.0f, 5, -7.7f), Kind.Block),
        ("walkway -> east stair top",              new Vector3(9.0f, 5, -15.6f), Kind.Go),
        ("east stair down",                        new Vector3(9.0f, 0, -6.4f), Kind.Go),
        ("step off the stair foot (north)",        new Vector3(9.0f, 0, -5.8f), Kind.Go),
        ("stair foot -> lounge ring (NE gap)",     new Vector3(5.0f, 0, -8.0f), Kind.Go),
        ("ring north side",                        new Vector3(-1.0f, 0, -7.6f), Kind.Go),
        ("walk into a lounge sofa (NW, head-on)",  new Vector3(-3.6f, 0, -12.0f), Kind.Block),
        ("back to the ring north side",            new Vector3(-1.0f, 0, -7.6f), Kind.Go),
        ("-> the shop counter",                    new Vector3(-5.6f, 0, -13.5f), Kind.Go),
        ("counter -> north of the counter",        new Vector3(-4.5f, 0, -8.6f), Kind.Go),
        ("-> west corridor",                       new Vector3(-11.0f, 0, -6.5f), Kind.Go),
        ("corridor -> kitchen door",               new Vector3(-11.0f, 0, -11.8f), Kind.Go),
        ("through the kitchen door",               new Vector3(-13.5f, 0, -11.8f), Kind.Go),
    };

    static int leg; static float legStart, lastMove, jumpUntil; static Vector3 lastPos; static StringBuilder log;
    static ElfWorkshop.ElfController elf;

    public static string Start()
    {
        if (!EditorApplication.isPlaying) return "enter Play mode first";
        var hub = SceneManager.GetSceneByName("Env_Hub");
        elf = Object.FindAnyObjectByType<ElfWorkshop.ElfController>();
        if (!elf) return "no ElfController in the scene";
        Time.timeScale = 1f;
        var cc = elf.GetComponent<CharacterController>();
        cc.enabled = false; elf.transform.SetPositionAndRotation(new Vector3(-2.5f, 0.05f, -2.2f), Quaternion.Euler(0, 180, 0)); cc.enabled = true;
        log = new StringBuilder($"Env_Hub loaded by HubLoader: {hub.isLoaded}\nleg | result | time s | elf at\n");
        leg = 0; legStart = Time.time; lastMove = Time.time; lastPos = elf.transform.position;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        SessionState.SetString("HubPlaytest", "running");
        return "driving the elf: " + Legs.Length + " legs";
    }

    public static string Result() => SessionState.GetString("HubPlaytest", "not started");

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !elf) { Finish("play mode ended"); return; }
        var (label, target, kind) = Legs[leg];
        var pos = elf.transform.position;
        var to = target - pos; to.y = 0;
        elf.CanMove = true;
        if (to.magnitude > 0.05f) elf.transform.rotation = Quaternion.LookRotation(to.normalized);
        bool jump = kind == Kind.Jump && Time.time > jumpUntil;
        if (jump) jumpUntil = Time.time + 0.6f;
        InputSystem.QueueStateEvent(Keyboard.current, jump ? new KeyboardState(Key.W, Key.Space) : new KeyboardState(Key.W));
        if ((pos - lastPos).magnitude > 0.01f) { lastMove = Time.time; lastPos = pos; }
        float t = Time.time - legStart;
        bool arrived = to.magnitude < 0.4f;
        bool stalled = Time.time - lastMove > 1.5f || t > 25f;
        if (kind != Kind.Go && t > 3.0f) stalled = true;   // blocks: push for 3 s
        if (!arrived && !stalled) return;
        string res = kind == Kind.Go ? (arrived ? "OK arrived" : "FAIL stuck")
                                     : (arrived ? "FAIL went through" : "OK blocked");
        log.Append($"{label} | {res} | {t:0.0} | {pos.x:0.0},{pos.y:0.00},{pos.z:0.0}\n");
        leg++; legStart = Time.time; lastMove = Time.time;
        if (leg >= Legs.Length) Finish("done");
    }

    static void Finish(string why)
    {
        EditorApplication.update -= Tick;
        if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        SessionState.SetString("HubPlaytest", (log?.ToString() ?? "") + why);
    }
}
