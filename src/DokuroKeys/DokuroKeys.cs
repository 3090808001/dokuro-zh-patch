// DokuroKeys: in-game key config UI + input remapping hub for Dokuro (Unity 4.2, .NET 3.5)
// Compiled with csc 3.5 against Unity's own mscorlib/System/UnityEngine.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace DokuroKeys
{
    public static class Hub
    {
        public static readonly string[] Names = { "Left", "Right", "Up", "Down", "Jump", "Attack", "Pick", "Change", "Pause" };
        public static readonly KeyCode[] Defaults = { KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S, KeyCode.Space, KeyCode.Q, KeyCode.F, KeyCode.Tab, KeyCode.Escape };
        public static KeyCode[] Keys = { KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S, KeyCode.Space, KeyCode.Q, KeyCode.F, KeyCode.Tab, KeyCode.Escape };

        public static bool UiOpen;
        public static bool CloseRequested;
        static bool loaded;

        public static string ConfigDir
        {
            get
            {
                string data = Application.dataPath;
                string root = Path.GetFullPath(Path.Combine(data, ".."));
                return Path.Combine(root, "_mod");
            }
        }
        public static string ConfigPath { get { return Path.Combine(ConfigDir, "keymap.cfg"); } }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string[] lines = File.ReadAllLines(ConfigPath);
                    for (int li = 0; li < lines.Length; li++)
                    {
                        string ln = lines[li];
                        int eq = ln.IndexOf('=');
                        if (eq <= 0) continue;
                        string nm = ln.Substring(0, eq).Trim();
                        string val = ln.Substring(eq + 1).Trim();
                        int vi;
                        if (!int.TryParse(val, out vi)) continue;
                        KeyCode kc = (KeyCode)vi;
                        if (!Enum.IsDefined(typeof(KeyCode), kc)) continue;
                        for (int i = 0; i < Names.Length; i++)
                            if (Names[i] == nm) Keys[i] = kc;
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[DokuroKeys] load failed: " + e.Message); }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < Names.Length; i++)
                    sb.Append(Names[i]).Append('=').Append((int)Keys[i]).Append('\n');
                File.WriteAllText(ConfigPath, sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("[DokuroKeys] save failed: " + e.Message); }
        }

        public static void ResetDefaults()
        {
            for (int i = 0; i < Keys.Length; i++) Keys[i] = Defaults[i];
        }

        public static void Open()
        {
            Load();
            UiOpen = true;
            CloseRequested = false;
            KeyUI.Show();
        }

        public static bool PauseKeyUpdate()
        {
            if (!UiOpen) return false;
            if (!CloseRequested) return false;
            UiOpen = false;
            CloseRequested = false;
            Save();
            KeyUI.Hide();
            return true;
        }

        public static void RequestClose() { CloseRequested = true; }

        // ---------------------------------------------------------------- input interception
        static int ButtonIndex(string name)
        {
            switch (name)
            {
                case "Jump": return 4;
                case "Fire1": return 5;
                case "Fire3": return 6;
                case "Change": return 7;
                case "Pause": return 8;
                default: return -1;
            }
        }

        public static bool GetKey(KeyCode k) { if (UiOpen) return false; return Input.GetKey(k); }
        public static bool GetKeyDown(KeyCode k) { if (UiOpen) return false; return Input.GetKeyDown(k); }
        public static bool GetKeyUp(KeyCode k) { if (UiOpen) return false; return Input.GetKeyUp(k); }

        public static bool GetButton(string n)
        {
            if (UiOpen) return false;
            int i = ButtonIndex(n);
            if (i >= 0) return Input.GetKey(Keys[i]);
            return Input.GetButton(n);
        }
        public static bool GetButtonDown(string n)
        {
            if (UiOpen) return false;
            int i = ButtonIndex(n);
            if (i >= 0) return Input.GetKeyDown(Keys[i]);
            return Input.GetButtonDown(n);
        }
        public static bool GetButtonUp(string n)
        {
            if (UiOpen) return false;
            int i = ButtonIndex(n);
            if (i >= 0) return Input.GetKeyUp(Keys[i]);
            return Input.GetButtonUp(n);
        }

        static float AxisX()
        {
            float v = 0f;
            if (Input.GetKey(Keys[1])) v += 1f;
            if (Input.GetKey(Keys[0])) v -= 1f;
            return v;
        }
        static float AxisY()
        {
            float v = 0f;
            if (Input.GetKey(Keys[2])) v += 1f;
            if (Input.GetKey(Keys[3])) v -= 1f;
            return v;
        }

        public static float GetAxis(string n)
        {
            if (UiOpen) return 0f;
            if (n == "Horizontal") return AxisX();
            if (n == "Vertical") return AxisY();
            return Input.GetAxis(n);
        }
        public static float GetAxisRaw(string n)
        {
            if (UiOpen) return 0f;
            if (n == "Horizontal") return AxisX();
            if (n == "Vertical") return AxisY();
            return Input.GetAxisRaw(n);
        }
    }

    public class KeyUI : MonoBehaviour
    {
        static KeyUI inst;
        static Texture2D white;
        static GUIStyle[] styles;
        static Font uiFont;
        static bool fontTried;

        int hoverRow = -1;
        int captureRow = -1;
        string msg = "";
        float msgUntil = 0f;

        const int NROWS = 10;
        const float BaseW = 1920f, BaseH = 1080f;
        const float RowX = 140f, RowY = 190f, RowW = 1640f, RowH = 60f, RowGap = 6f;
        const float Btn1X = 140f, Btn2X = 410f, BtnY = 890f, BtnW = 230f, BtnH = 58f;

        static readonly string[] RowLabels = {
            "向左移动", "向右移动", "向上移动", "向下移动", "跳跃",
            "攻击 / 互动", "拿道具 / 抱公主", "变身（骷髅 / 王子）", "暂停", "屏幕粉笔输入"
        };

        public static void Show()
        {
            if (inst == null)
            {
                GameObject go = new GameObject("DokuroKeyUI");
                UnityEngine.Object.DontDestroyOnLoad(go);
                inst = go.AddComponent(typeof(KeyUI)) as KeyUI;
            }
            if (inst != null) inst.OnShown();
        }

        public static void Hide()
        {
            if (inst != null) inst.enabled = false;
        }

        void OnShown()
        {
            captureRow = -1;
            msg = "";
            enabled = true;
            TryResolveFont();
        }

        static void TryResolveFont()
        {
            if (fontTried && uiFont != null) return;
            fontTried = true;
            try
            {
                Assembly asm = null;
                Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < all.Length; i++)
                    if (all[i].GetName().Name == "Assembly-CSharp") asm = all[i];
                if (asm == null) return;
                Type gt = asm.GetType("Global");
                if (gt == null) return;
                MethodInfo gi = gt.GetMethod("GetInstance", BindingFlags.Public | BindingFlags.Static);
                if (gi == null) return;
                object g = gi.Invoke(null, null);
                if (g == null) return;
                FieldInfo ff = gt.GetField("font");
                if (ff == null) return;
                Font[] fonts = ff.GetValue(g) as Font[];
                if (fonts != null && fonts.Length > 0 && fonts[0] != null) uiFont = fonts[0];
            }
            catch (Exception e) { Debug.LogWarning("[DokuroKeys] font resolve failed: " + e.Message); }
        }

        static GUIStyle Style(int align)
        {
            if (styles == null) styles = new GUIStyle[3];
            if (styles[align] == null)
            {
                GUIStyle s = new GUIStyle();
                s.font = uiFont != null ? uiFont : GUI.skin.font;
                s.fontSize = 19;
                s.wordWrap = false;
                s.richText = false;
                s.alignment = align == 0 ? TextAnchor.MiddleLeft : (align == 1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight);
                s.normal.textColor = Color.white;
                styles[align] = s;
            }
            if (uiFont != null) styles[align].font = uiFont;
            return styles[align];
        }

        static void DrawRect(Rect r, Color c)
        {
            if (white == null)
            {
                white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        static void DrawText(Rect r, string text, float scale, Color col, int align)
        {
            GUIStyle st = Style(align);
            st.normal.textColor = col;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(r.x, r.y, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.Label(new Rect(0f, 0f, r.width / scale, r.height / scale), text, st);
            GUI.matrix = old;
        }

        static float Scale()
        {
            float sx = Screen.width / BaseW;
            float sy = Screen.height / BaseH;
            return sx < sy ? sx : sy;
        }

        static Vector2 ToDesign(Vector3 mouse)
        {
            float s = Scale();
            float ox = (Screen.width - BaseW * s) * 0.5f;
            float oy = (Screen.height - BaseH * s) * 0.5f;
            return new Vector2((mouse.x - ox) / s, (Screen.height - mouse.y - oy) / s);
        }

        static Rect RowRect(int i) { return new Rect(RowX, RowY + i * (RowH + RowGap), RowW, RowH); }
        static Rect BtnDefault { get { return new Rect(Btn1X, BtnY, BtnW, BtnH); } }
        static Rect BtnBack { get { return new Rect(Btn2X, BtnY, BtnW, BtnH); } }

        void SetMsg(string s)
        {
            msg = s;
            msgUntil = Time.realtimeSinceStartup + 4f;
        }

        static bool IsReserved(KeyCode k)
        {
            if (k == KeyCode.None || k == KeyCode.Escape) return true;
            string n = k.ToString();
            if (n.StartsWith("Mouse")) return true;
            if (n.StartsWith("Joystick")) return true;
            return false;
        }

        public static string KeyName(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.Space: return "空格";
                case KeyCode.Escape: return "Esc";
                case KeyCode.Tab: return "Tab";
                case KeyCode.Return: return "回车";
                case KeyCode.KeypadEnter: return "小键盘回车";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.LeftShift: return "左Shift";
                case KeyCode.RightShift: return "右Shift";
                case KeyCode.LeftControl: return "左Ctrl";
                case KeyCode.RightControl: return "右Ctrl";
                case KeyCode.LeftAlt: return "左Alt";
                case KeyCode.RightAlt: return "右Alt";
                case KeyCode.Backspace: return "退格";
                case KeyCode.Mouse0: return "鼠标左键";
                case KeyCode.Mouse1: return "鼠标右键";
                case KeyCode.CapsLock: return "CapsLock";
                default: return k.ToString();
            }
        }

        void Update()
        {
            if (!Hub.UiOpen) { enabled = false; return; }
            if (uiFont == null) TryResolveFont();
            Vector2 d = ToDesign(Input.mousePosition);
            hoverRow = -1;
            for (int i = 0; i < NROWS; i++)
                if (RowRect(i).Contains(d)) { hoverRow = i; break; }

            bool click = Input.GetMouseButtonDown(0);
            if (captureRow >= 0)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { captureRow = -1; SetMsg("已取消修改。"); return; }
                KeyCode got = KeyCode.None;
                Array vals = Enum.GetValues(typeof(KeyCode));
                for (int i = 0; i < vals.Length; i++)
                {
                    KeyCode k = (KeyCode)vals.GetValue(i);
                    if (IsReserved(k)) continue;
                    if (Input.GetKeyDown(k)) { got = k; break; }
                }
                if (got != KeyCode.None)
                {
                    int idx = captureRow;
                    KeyCode oldKey = Hub.Keys[idx];
                    for (int j = 0; j < Hub.Keys.Length; j++)
                        if (j != idx && Hub.Keys[j] == got) Hub.Keys[j] = oldKey;
                    Hub.Keys[idx] = got;
                    captureRow = -1;
                    Hub.Save();
                    SetMsg("已保存：" + RowLabels[idx] + " = " + KeyName(got) + "。");
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) { Hub.RequestClose(); return; }
            if (!click) return;
            if (BtnDefault.Contains(d)) { Hub.ResetDefaults(); Hub.Save(); SetMsg("已恢复默认键位。"); return; }
            if (BtnBack.Contains(d)) { Hub.RequestClose(); return; }
            if (hoverRow >= 0 && hoverRow < 9) { captureRow = hoverRow; msg = ""; return; }
            if (hoverRow == 9) SetMsg("屏幕粉笔输入固定使用鼠标左键。");
        }

        void OnGUI()
        {
            if (!Hub.UiOpen) return;
            float s = Scale();
            float ox = (Screen.width - BaseW * s) * 0.5f;
            float oy = (Screen.height - BaseH * s) * 0.5f;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(s, s, 1f));

            DrawRect(new Rect(0f, 0f, BaseW, BaseH), new Color(0.055f, 0.065f, 0.085f, 0.98f));
            DrawRect(new Rect(0f, 0f, BaseW, 8f), new Color(0.85f, 0.55f, 0.20f, 1f));
            DrawRect(new Rect(RowX, 168f, RowW, 2f), new Color(0.35f, 0.38f, 0.45f, 1f));

            DrawText(new Rect(RowX, 22f, 900f, 70f), "键位设置", 2.2f, new Color(1f, 0.92f, 0.72f, 1f), 0);
            DrawText(new Rect(RowX, 110f, RowW, 40f), "用鼠标点击一行，然后按下想要使用的新按键。按 Esc 取消或关闭此页面。", 1.05f, new Color(0.75f, 0.78f, 0.85f, 1f), 0);
            DrawText(new Rect(1500f, 30f, 280f, 40f), "暂停菜单 → ?", 1.05f, new Color(0.65f, 0.68f, 0.75f, 1f), 2);

            for (int i = 0; i < NROWS; i++)
            {
                Rect rr = RowRect(i);
                bool fixedRow = (i == 9);
                bool cap = (captureRow == i);
                bool hov = (hoverRow == i);
                Color bg;
                if (cap) bg = new Color(0.35f, 0.26f, 0.10f, 1f);
                else if (hov) bg = new Color(0.16f, 0.19f, 0.26f, 1f);
                else bg = (i % 2 == 0) ? new Color(0.10f, 0.115f, 0.15f, 1f) : new Color(0.082f, 0.095f, 0.125f, 1f);
                DrawRect(rr, bg);
                DrawRect(new Rect(rr.x, rr.y, 5f, rr.height), cap ? new Color(1f, 0.75f, 0.25f, 1f) : new Color(0.42f, 0.46f, 0.55f, 1f));
                DrawText(new Rect(rr.x + 30f, rr.y, 800f, rr.height), RowLabels[i], 1.25f, new Color(0.96f, 0.96f, 0.96f, 1f), 0);

                string val;
                Color vc = new Color(0.98f, 0.90f, 0.60f, 1f);
                if (fixedRow) { val = "鼠标左键（固定）"; vc = new Color(0.72f, 0.74f, 0.80f, 1f); }
                else if (cap) { val = "请按下新按键…"; vc = new Color(1f, 0.80f, 0.30f, 1f); }
                else val = KeyName(Hub.Keys[i]);
                DrawText(new Rect(rr.x + rr.width - 560f, rr.y, 520f, rr.height), val, 1.25f, vc, 2);
            }

            DrawRect(BtnDefault, new Color(0.22f, 0.27f, 0.36f, 1f));
            DrawRect(BtnBack, new Color(0.22f, 0.27f, 0.36f, 1f));
            DrawText(BtnDefault, "恢复默认", 1.15f, new Color(0.96f, 0.96f, 0.96f, 1f), 1);
            DrawText(BtnBack, "返回", 1.15f, new Color(0.96f, 0.96f, 0.96f, 1f), 1);
            if (msg.Length > 0 && Time.realtimeSinceStartup < msgUntil)
                DrawText(new Rect(Btn2X + BtnW + 40f, BtnY, 1100f, BtnH), msg, 1.05f, new Color(0.75f, 0.90f, 0.70f, 1f), 0);
            DrawText(new Rect(RowX, BtnY + 84f, RowW, 40f), "提示：冲突的按键会自动互换；设置保存在 _mod\\keymap.cfg，随时可用「恢复默认」还原。", 0.92f, new Color(0.55f, 0.58f, 0.66f, 1f), 0);

            GUI.matrix = old;
        }
    }
}
