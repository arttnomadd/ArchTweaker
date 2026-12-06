// ArchTweaker: the Windows AI page (3.47): Copilot, Recall, Click to Do and the AI in Paint, Notepad, Explorer and Edge.
namespace ArchTweaker
{
    public static partial class Catalog
    {
        // 3.47: one page for every Windows AI switch. The Copilot, Recall, Copilot button and Paint AI tweaks move here
        // from Privacy and Interface (same ids, so applied states and presets stay). Each switch is a documented policy
        // value and undo deletes it. AI that Windows gives no switch for (Photos, some Office features) is named in
        // the page subtitle instead of faked with a tweak.
        static readonly string[] ToWindowsAi = { "copilot", "recall", "ui_copilotbtn", "priv_paintai" };

        static void AddWindowsAi()
        {
            string A = Cat.WindowsAi, priv = PRESET_PRIVACY;
            T("ai_clicktodo", A, "Turn off Click to Do", "Turns off Click to Do, the AI actions on whatever is on the screen (Windows key + click, Copilot+ PCs). Policy DisableClickToDo.")
                .Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1, null)
                .Dw(CU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1, null)
                .W11().In(priv);
            T("ai_notepad", A, "Notepad: no AI features (Copilot, writing tools)", "Turns off Rewrite, Summarize and the other AI writing tools in Notepad by policy (Notepad 11.2503 and newer).")
                .Dw(LM, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1, null)
                .W11().In(priv);
            T("ai_explorer", A, "Hide AI actions in File Explorer", "Removes the AI actions section from the File Explorer right-click menu. Older Windows 11 builds ignore the value.")
                .Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideAIActionsMenu", 1, null)
                .W11().NeedsRelogon().In(priv);
            T("ai_edgebar", A, "Edge: hide the sidebar and its Copilot button", "Turns off the Edge sidebar, which holds the Copilot button, by policy (HubsSidebarEnabled). Edge then says that your organization manages the browser.")
                .Dw(LM, @"SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", 0, null)
                .In(priv);

            foreach (var t in all)
                if (System.Array.IndexOf(ToWindowsAi, t.Id) >= 0) t.Category = A;
        }
    }
}
