using Godot;
namespace Verdanthold;

/// <summary>Shows what is new, downloads the update when the player asks for it, and hands over to the installer.</summary>
public sealed partial class UpdatePanel : VBoxContainer
{
    public Updater U; public Action Back; ProgressBar bar; Label say; Button go, back; CancellationTokenSource stop;
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 10); AddChild(Ui.Text("Update to " + U.Info.Version, 32, Ui.Ink, true)); AddChild(Ui.Text($"You have {Updater.Current}. Your worlds and settings are kept.", 15, Ui.Dim));
        var notes = Ui.V(6); notes.SizeFlagsHorizontal = SizeFlags.ExpandFill; foreach (var n in U.Info.Notes) { var l = Ui.Text(n, 16); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; notes.AddChild(l); } var sc = new ScrollContainer { CustomMinimumSize = new(520, 200), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; sc.AddChild(notes); AddChild(sc);
        say = Ui.Text(Updater.Installed ? $"Download size: {Mb(U.Pick.Size)}" : "This copy was not installed, so please get the new version from the download page.", 15, Ui.Dim); say.AutowrapMode = TextServer.AutowrapMode.WordSmart; AddChild(say);
        bar = new ProgressBar { MaxValue = 1, Step = .001, Visible = false, CustomMinimumSize = new(0, 24) }; AddChild(bar);
        go = Ui.Btn(Updater.Installed ? "Download and install" : "Open the download page", () => { if (Updater.Installed) Run(); else OS.ShellOpen(Updater.Page); }); AddChild(go); back = Ui.Btn("Not now", () => { if (stop != null) stop.Cancel(); else Back(); }); AddChild(back);
    }
    static string Mb(long n) => $"{Math.Max(1, n / 1048576)} MB";
    public override void _Process(double dt) { if (stop == null) return; bar.Value = U.Progress; say.Text = U.Held ? "Your antivirus is checking the update. This can take a few minutes. The game closes by itself when it is ready." : U.Ready != null ? "Starting the installer. This can take a minute." : $"{Mb((long)(U.Progress * U.Pick.Size))} of {Mb(U.Pick.Size)}"; }
    public override void _ExitTree() => stop?.Cancel();
    async void Run()
    {
        go.Disabled = true; bar.Visible = true; back.Text = "Cancel"; string fault = null; stop = new();
        try { await U.Download(stop.Token); stop.Token.ThrowIfCancellationRequested(); await U.Start(stop.Token); Main.I.GetTree().Quit(); return; }
        catch (OperationCanceledException) { fault = "The update was stopped. You can try again."; }
        catch (Exception e) { GD.PrintErr("update: ", e.Message); fault = "The update was not installed: " + e.Message + "."; }
        stop = null; if (!IsInstanceValid(this) || !IsInsideTree()) return; go.Disabled = false; bar.Visible = false; back.Text = "Not now"; say.Text = fault;
    }
}
