using System;
using System.Drawing;
using System.Windows.Forms;

public class GameForm : Form
{
    private BufferedPanel canvas;
    private GameEngine engine;
    private Button btnBuildHut;
    private Button btnBuildCamp;
    private Button btnTrainSoldier;
    private Label lblQueue;
    private string pendingBuildType = null;

    public GameForm()
    {
        Text = "Towns - Prototype";
        ClientSize = new Size(1000, 700);

        engine = new GameEngine(12, 12);

        canvas = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Color.CornflowerBlue };
        canvas.Paint += Canvas_Paint;
        canvas.MouseClick += Canvas_MouseClick;
        canvas.MouseDown += Canvas_MouseDown;
        canvas.MouseMove += Canvas_MouseMove;
        canvas.MouseUp += Canvas_MouseUp;
        canvas.MouseWheel += Canvas_MouseWheel;
        canvas.MouseEnter += (s, e) => canvas.Focus();

        var panel = new Panel { Dock = DockStyle.Right, Width = 260, BackColor = SystemColors.ControlLight };

        btnBuildHut = new Button { Text = "Build Hut", Location = new Point(10, 10), Width = 220 };
        btnBuildHut.Click += (s, e) => { pendingBuildType = "Hut"; btnBuildHut.Text = "Placing: Hut (click map)"; btnBuildCamp.Text = "Build Army Camp"; };

        btnBuildCamp = new Button { Text = "Build Army Camp", Location = new Point(10, 90), Width = 220 };
        btnBuildCamp.Click += (s, e) => { pendingBuildType = "ArmyCamp"; btnBuildCamp.Text = "Placing: ArmyCamp (click map)"; btnBuildHut.Text = "Build Hut"; };

        btnTrainSoldier = new Button { Text = "Train Soldier", Location = new Point(10, 50), Width = 220 };
        btnTrainSoldier.Click += (s, e) => { engine.TrainingQueue.Enqueue("Soldier"); UpdateQueueLabel(); };

        lblQueue = new Label { Text = "Queue: 0", Location = new Point(10, 130), Width = 220 };

        panel.Controls.Add(btnBuildHut);
        panel.Controls.Add(btnBuildCamp);
        panel.Controls.Add(btnTrainSoldier);
        panel.Controls.Add(lblQueue);

        Controls.Add(canvas);
        Controls.Add(panel);

        var timer = new System.Windows.Forms.Timer { Interval = 100 }; // 10 FPS update
        timer.Tick += (s, e) => { engine.Update(); canvas.Invalidate(); UpdateQueueLabel(); };
        timer.Start();
    }

    // Panning / zooming state
    private bool isPanning = false;
    private Point lastPanPoint;

    private void UpdateQueueLabel()
    {
        lblQueue.Text = $"Queue: {engine.TrainingQueue.Count}";
    }

    private void Canvas_MouseClick(object sender, MouseEventArgs e)
    {
        var tile = engine.ScreenToIso(e.Location, canvas.ClientSize);
        if (!string.IsNullOrEmpty(pendingBuildType))
        {
            engine.PlaceBuilding((int)tile.X, (int)tile.Y, pendingBuildType);
            // reset UI
            if (pendingBuildType == "Hut") btnBuildHut.Text = "Build Hut";
            if (pendingBuildType == "ArmyCamp") btnBuildCamp.Text = "Build Army Camp";
            pendingBuildType = null;
        }
    }

    private void Canvas_MouseDown(object sender, MouseEventArgs e)
    {
        canvas.Focus();
        if (e.Button == MouseButtons.Right)
        {
            isPanning = true;
            lastPanPoint = e.Location;
            canvas.Capture = true;
        }
    }

    private void Canvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!isPanning) return;
        var dx = e.Location.X - lastPanPoint.X;
        var dy = e.Location.Y - lastPanPoint.Y;
        engine.Camera = new PointF(engine.Camera.X + dx, engine.Camera.Y + dy);
        lastPanPoint = e.Location;
        canvas.Invalidate();
    }

    private void Canvas_MouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            isPanning = false;
            canvas.Capture = false;
        }
    }

    private void Canvas_MouseWheel(object sender, MouseEventArgs e)
    {
        // keep map point under cursor stationary while zooming
        var mouse = e.Location;
        var beforeIso = engine.ScreenToIso(mouse, canvas.ClientSize);
        float oldZoom = engine.Zoom;
        float scale = e.Delta > 0 ? 1.12f : (1f / 1.12f);
        engine.Zoom = Math.Max(0.3f, Math.Min(3.0f, engine.Zoom * scale));
        var afterScreen = engine.IsoToScreenPublic(beforeIso.X, beforeIso.Y, canvas.ClientSize);
        // adjust camera so that the same iso point appears under the mouse
        engine.Camera = new PointF(engine.Camera.X + (mouse.X - afterScreen.X), engine.Camera.Y + (mouse.Y - afterScreen.Y));
        canvas.Invalidate();
    }

    private void Canvas_Paint(object sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
        engine.Draw(e.Graphics, canvas.ClientSize);
    }
}

class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        DoubleBuffered = true;
    }
}
