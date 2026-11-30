using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // UI_Pause logic (UI.md screen 5). Particle & UI restyles the prefab; this only needs the object names:
    // btn_resume, btn_settings, btn_invite, btn_leave_night, btn_quit_desktop, pause_online, btn_skip_tutorial (optional).
    // "Leave", "Quit" and "Skip tutorial" ask for a second click within 3 s.
    public class PauseMenu : MonoBehaviour
    {
        public event Action Resume, OpenSettings, Leave, Quit, Invite, SkipTutorial;

        Button leave, quit, invite, skip;
        TMP_Text leaveLabel, quitLabel, skipLabel;
        GameObject onlineLine;
        string leaveText, quitText, skipText;
        float armedLeave = -1f, armedQuit = -1f, armedSkip = -1f;

        void Awake()
        {
            Btn("btn_resume")?.onClick.AddListener(() => Resume?.Invoke());
            Btn("btn_settings")?.onClick.AddListener(() => OpenSettings?.Invoke());
            invite = Btn("btn_invite"); invite?.onClick.AddListener(() => Invite?.Invoke());
            leave = Btn("btn_leave_night"); leave?.onClick.AddListener(() => Confirm(ref armedLeave, leaveLabel, Leave));
            quit = Btn("btn_quit_desktop"); quit?.onClick.AddListener(() => Confirm(ref armedQuit, quitLabel, Quit));
            leaveLabel = leave ? leave.GetComponentInChildren<TMP_Text>(true) : null; leaveText = leaveLabel ? leaveLabel.text : "";
            quitLabel = quit ? quit.GetComponentInChildren<TMP_Text>(true) : null; quitText = quitLabel ? quitLabel.text : "";
            skip = Btn("btn_skip_tutorial"); skip?.onClick.AddListener(() => Confirm(ref armedSkip, skipLabel, SkipTutorial)); // optional (guided round only)
            skipLabel = skip ? skip.GetComponentInChildren<TMP_Text>(true) : null; skipText = skipLabel ? skipLabel.text : "";
            var line = Find("pause_online"); onlineLine = line ? line.gameObject : null;
        }

        public void Show(bool online, bool canInvite, bool canSkipTutorial = false)
        {
            if (skip) skip.gameObject.SetActive(canSkipTutorial);
            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // above HUD bits created at runtime
            if (onlineLine) onlineLine.SetActive(online);
            if (invite) invite.gameObject.SetActive(canInvite);
            Disarm();
            var resume = Btn("btn_resume"); if (resume) resume.Select(); // default focus (controller)
        }

        public void Hide() { Disarm(); gameObject.SetActive(false); }

        void Confirm(ref float armedAt, TMP_Text label, Action action)
        {
            if (armedAt >= 0f && Time.unscaledTime - armedAt < 3f) { Disarm(); action?.Invoke(); return; }
            Disarm();
            armedAt = Time.unscaledTime;
            if (label) label.text = "Click again to confirm";
        }

        void Disarm()
        {
            armedLeave = armedQuit = armedSkip = -1f;
            if (skipLabel) skipLabel.text = skipText;
            if (leaveLabel) leaveLabel.text = leaveText;
            if (quitLabel) quitLabel.text = quitText;
        }

        void Update()
        {
            if ((armedLeave >= 0f && Time.unscaledTime - armedLeave >= 3f) || (armedQuit >= 0f && Time.unscaledTime - armedQuit >= 3f)
                || (armedSkip >= 0f && Time.unscaledTime - armedSkip >= 3f)) Disarm();
        }

        Transform Find(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        Button Btn(string n) { var t = Find(n); return t ? t.GetComponent<Button>() : null; }
    }
}
