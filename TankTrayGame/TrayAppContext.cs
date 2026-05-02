using System;
using System.Drawing;
using System.Windows.Forms;

namespace TankTrayGame
{
    public class TrayAppContext : ApplicationContext
    {
        // Configura tu 8BitDo para que el botón A = F13 y botón B = F14
        // Esas teclas no existen en teclados normales → nunca interfieren
        public static readonly Keys KeyLeft  = Keys.F13;
        public static readonly Keys KeyRight = Keys.F14;

        private NotifyIcon trayIcon;
        private GameForm gameForm;
        private ContextMenuStrip trayMenu;
        private GlobalKeyboardHook keyboardHook;

        private bool keyLeftDown  = false;
        private bool keyRightDown = false;
        private int  bothHeldTicks = 0;
        private const int HOLD_TICKS_TO_OPEN = 30; // 30 x 100ms = 3 segundos
        private System.Windows.Forms.Timer holdTimer;

        public TrayAppContext()
        {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Abrir Juego", null, ShowGame);
            trayMenu.Items.Add("Salir", null, Exit);

            trayIcon = new NotifyIcon()
            {
                Icon = SystemIcons.Application,
                ContextMenuStrip = trayMenu,
                Visible = true,
                Text = "Tank Road Retro"
            };
            trayIcon.DoubleClick += ShowGame;

            // Hook global de teclado (detecta F13/F14 sin importar qué ventana tenga foco)
            keyboardHook = new GlobalKeyboardHook();
            keyboardHook.KeyDown += OnGlobalKeyDown;
            keyboardHook.KeyUp   += OnGlobalKeyUp;

            // Timer que revisa si ambos botones se mantienen 3 segundos
            holdTimer = new System.Windows.Forms.Timer { Interval = 100 };
            holdTimer.Tick += OnHoldTick;
            holdTimer.Start();
        }

        private void OnGlobalKeyDown(object sender, Keys key)
        {
            if (key == KeyLeft)  keyLeftDown  = true;
            if (key == KeyRight) keyRightDown = true;
        }

        private void OnGlobalKeyUp(object sender, Keys key)
        {
            if (key == KeyLeft)  { keyLeftDown  = false; bothHeldTicks = 0; }
            if (key == KeyRight) { keyRightDown = false; bothHeldTicks = 0; }
        }

        private void OnHoldTick(object sender, EventArgs e)
        {
            if (keyLeftDown && keyRightDown)
            {
                bothHeldTicks++;
                // Mostrar progreso visual en el tooltip
                int segsRestantes = (HOLD_TICKS_TO_OPEN - bothHeldTicks) / 10 + 1;
                trayIcon.Text = $"Tank Road - Abriendo en {segsRestantes}s...";

                if (bothHeldTicks >= HOLD_TICKS_TO_OPEN)
                {
                    bothHeldTicks = 0;
                    keyLeftDown   = false;
                    keyRightDown  = false;
                    trayIcon.Text = "Tank Road Retro";
                    ShowGame(this, EventArgs.Empty);
                }
            }
            else
            {
                bothHeldTicks = 0;
                trayIcon.Text = "Tank Road Retro";
            }
        }

        private void ShowGame(object sender, EventArgs e)
        {
            if (gameForm == null || gameForm.IsDisposed)
            {
                gameForm = new GameForm(keyboardHook);
                gameForm.FormClosed += (s, args) => { gameForm = null; };
                gameForm.Show();
            }
            else
            {
                gameForm.WindowState = FormWindowState.Normal;
                gameForm.BringToFront();
            }
        }

        private void Exit(object sender, EventArgs e)
        {
            holdTimer.Stop();
            keyboardHook.Dispose();
            trayIcon.Visible = false;
            Application.Exit();
        }
    }
}
