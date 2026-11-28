// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Runtime.InteropServices;

namespace NetProfileNext;

/// <summary>A menu entry of the tray icon (favorite profile).</summary>
internal sealed record TrayMenuItem(string Text, bool IsChecked, Action Action);

/// <summary>
/// Icon in the notification area (Shell_NotifyIcon); WinUI has no API for it. The messages of the icon are received
/// by subclassing the main window. A click shows a menu with the favorites, "Open" and "Exit".
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const uint WM_NULL = 0, WM_LBUTTONUP = 0x202, WM_RBUTTONUP = 0x205, WM_APP_TRAY = 0x8000 + 1;
    private const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2;
    private const uint NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4, NIF_INFO = 0x10;
    private const uint MF_STRING = 0, MF_GRAYED = 1, MF_CHECKED = 8, MF_SEPARATOR = 0x800;
    private const uint TPM_RIGHTBUTTON = 2, TPM_NONOTIFY = 0x80, TPM_RETURNCMD = 0x100;
    private const int CommandOpen = 1, CommandExit = 2, CommandFirstItem = 100;

    private readonly IntPtr window;
    private readonly SubclassProc subclass; // kept alive while the window uses it
    private readonly uint taskbarCreated;
    private readonly IntPtr icon;
    private readonly string tip;
    private bool disposed;

    /// <summary>Entries above "Open" and "Exit", requested each time the menu is shown.</summary>
    public Func<IReadOnlyList<TrayMenuItem>> GetItems { get; init; } = () => Array.Empty<TrayMenuItem>();
    public string EmptyText { get; init; } = "";
    public string OpenText { get; init; } = "Open";
    public string ExitText { get; init; } = "Exit";
    public event Action? OpenRequested;
    public event Action? ExitRequested;

    public TrayIcon(IntPtr window, string iconFile, string tip)
    {
        this.window = window;
        this.tip = tip;
        int size = GetSystemMetrics(49 /* SM_CXSMICON */);
        icon = LoadImage(IntPtr.Zero, iconFile, 1 /* IMAGE_ICON */, size, size, 0x10 /* LR_LOADFROMFILE */);
        taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        subclass = WindowProc;
        SetWindowSubclass(window, subclass, 1, UIntPtr.Zero);
        Add();
    }

    private void Add()
    {
        var data = NewData(NIF_MESSAGE | NIF_ICON | NIF_TIP);
        Shell_NotifyIcon(NIM_ADD, ref data);
    }

    private NotifyIconData NewData(uint flags) => new()
    {
        Size = (uint)Marshal.SizeOf<NotifyIconData>(),
        Window = window,
        Id = 1,
        Flags = flags,
        CallbackMessage = WM_APP_TRAY,
        Icon = icon,
        Tip = tip,
        Info = "",
        InfoTitle = "",
    };

    /// <summary>Shows a notification of the icon (1 = information, 2 = warning, 3 = error).</summary>
    public void ShowBalloon(string title, string message, uint kind)
    {
        var data = NewData(NIF_INFO);
        data.InfoTitle = title.Length > 63 ? title[..63] : title;
        data.Info = message.Length == 0 ? " " : message.Length > 255 ? message[..255] : message;
        data.InfoFlags = kind;
        Shell_NotifyIcon(NIM_MODIFY, ref data);
    }

    private IntPtr WindowProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
    {
        if (message == WM_APP_TRAY)
        {
            uint mouse = (uint)lParam.ToInt64() & 0xFFFF;
            if (mouse is WM_LBUTTONUP or WM_RBUTTONUP)
                ShowMenu();
            return IntPtr.Zero;
        }
        if (message == taskbarCreated && taskbarCreated != 0)
            Add(); // Explorer has been restarted
        return DefSubclassProc(hWnd, message, wParam, lParam);
    }

    private void ShowMenu()
    {
        var items = GetItems();
        IntPtr menu = CreatePopupMenu();
        try
        {
            for (int i = 0; i < items.Count; i++)
                AppendMenu(menu, MF_STRING | (items[i].IsChecked ? MF_CHECKED : 0), (UIntPtr)(CommandFirstItem + i), items[i].Text.Replace("&", "&&"));
            if (items.Count == 0 && EmptyText.Length > 0)
                AppendMenu(menu, MF_STRING | MF_GRAYED, UIntPtr.Zero, EmptyText);
            AppendMenu(menu, MF_SEPARATOR, UIntPtr.Zero, null);
            AppendMenu(menu, MF_STRING, (UIntPtr)CommandOpen, OpenText);
            AppendMenu(menu, MF_STRING, (UIntPtr)CommandExit, ExitText);
            SetMenuDefaultItem(menu, CommandOpen, 0);

            GetCursorPos(out var point);
            // Required so that the menu closes when the user clicks elsewhere
            SetForegroundWindow(window);
            int command = TrackPopupMenuEx(menu, TPM_RIGHTBUTTON | TPM_NONOTIFY | TPM_RETURNCMD, point.X, point.Y, window, IntPtr.Zero);
            PostMessage(window, WM_NULL, IntPtr.Zero, IntPtr.Zero);

            if (command == CommandOpen)
                OpenRequested?.Invoke();
            else if (command == CommandExit)
                ExitRequested?.Invoke();
            else if (command >= CommandFirstItem && command - CommandFirstItem < items.Count)
                items[command - CommandFirstItem].Action();
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        var data = NewData(0);
        Shell_NotifyIcon(NIM_DELETE, ref data);
        RemoveWindowSubclass(window, subclass, 1);
        if (icon != IntPtr.Zero)
            DestroyIcon(icon);
    }

    // ------------------------------------------------------------------ Win32

    private delegate IntPtr SubclassProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint Size;
        public IntPtr Window;
        public uint Id;
        public uint Flags;
        public uint CallbackMessage;
        public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State;
        public uint StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint TimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags;
        public Guid Item;
        public IntPtr BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint message, ref NotifyIconData data);

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hWnd, SubclassProc proc, nuint id, UIntPtr data);

    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(IntPtr hWnd, SubclassProc proc, nuint id);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int cx, int cy, uint load);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string? text);

    [DllImport("user32.dll")]
    private static extern bool SetMenuDefaultItem(IntPtr menu, uint item, uint byPosition);

    [DllImport("user32.dll")]
    private static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr window, IntPtr parameters);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr menu);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
