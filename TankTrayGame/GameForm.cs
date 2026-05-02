using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TankTrayGame
{
    public class GameForm : Form
    {
        private Timer timer;
        private int playerLane = 1;
        private int lanes = 3;
        private int gridSize = 56;
        private int playerY;
        private int score = 0;
        private Random rand = new Random();
        private bool gameOver = false;

        // ── Dificultad progresiva ─────────────────────────────────
        private const float SPEED_START = 4f;
        private const float SPEED_MAX   = 18f;
        private const float SPEED_STEP  = 0.4f; // se suma cada X puntos
        private const int   LEVEL_EVERY = 5;    // subir nivel cada 5 esquivados
        private float speedFloat = SPEED_START;
        private int   obstacleSpeed => (int)speedFloat;
        private int   Level => (int)((speedFloat - SPEED_START) / SPEED_STEP) + 1;
        private bool keyLeftHeld  = false;
        private bool keyRightHeld = false;
        private int  bothHeldTicks = 0;
        private const int HOLD_TICKS_RESTART = 20;

        // ── Sistema de obstáculos por filas ──────────────────────
        // Cada "fila" puede tener 1 o 2 obstáculos; siempre deja ≥1 carril libre
        private struct Obstacle { public int Lane; public int Y; public int RowId; }
        private List<Obstacle> obstacles = new List<Obstacle>();
        private int nextSpawnY = 0;
        private int nextRowId  = 0;          // contador de filas generadas
        private HashSet<int> scoredRows = new HashSet<int>(); // filas ya contadas
        private Queue<int> freeLaneHistory = new Queue<int>();
        private const int FREE_HISTORY = 4;

        // ── Retro LCD ──────────────────────────────────────────────
        private const int CELL       = 9;   // px por "macro-pixel"
        private const int SP         = 5;   // sprite = 5x5 macro-pixels
        private const int SPRITE_PX  = SP * CELL;          // = 45
        // Hitbox basado en el sprite real + 2px de gracia
        private int HitMargin => (gridSize - SPRITE_PX) / 2 + 2;

        // Paleta tipo pantalla de tinta / Game Boy
        private static readonly Color LCD_BG    = Color.FromArgb( 15,  56,  15);
        private static readonly Color LCD_DARK  = Color.FromArgb( 48,  98,  48);
        private static readonly Color LCD_INK   = Color.FromArgb(155, 188,  15);
        private static readonly Color LCD_HI    = Color.FromArgb(220, 240,  80);
        private static readonly Font  LCD_FONT  = new Font("Consolas", 15, FontStyle.Bold);

        // Sprites pixel-art 5x5 (true = pixel encendido)
        private static readonly bool[,] SPR_PLAYER = {
            { false, true,  true,  true,  false },
            { true,  true,  true,  true,  true  },
            { true,  true,  true,  true,  true  },
            { false, true,  false, true,  false },
            { false, true,  false, true,  false },
        };
        private static readonly bool[,] SPR_ENEMY = {
            { false, true,  false, true,  false },
            { false, true,  false, true,  false },
            { true,  true,  true,  true,  true  },
            { true,  true,  true,  true,  true  },
            { false, true,  true,  true,  false },
        };
        private static readonly bool[,] SPR_BOOM = {
            { true,  false, true,  false, true  },
            { false, true,  false, true,  false },
            { true,  false, true,  false, true  },
            { false, true,  false, true,  false },
            { true,  false, true,  false, true  },
        };

        public GameForm(GlobalKeyboardHook hook)
        {
            this.Text = "Tank Road Retro";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.ClientSize = new Size(gridSize * lanes, 480);
            this.DoubleBuffered = true;
            this.BackColor = LCD_BG;
            playerY = this.ClientSize.Height - gridSize * 2;
            obstacles.Clear();
            nextSpawnY = -gridSize;
            freeLaneHistory.Clear();
            SpawnRows(8); // pre-llenar pantalla
            timer = new Timer();
            timer.Interval = 33;
            timer.Tick += (s, e) => { UpdateGame(); };
            timer.Start();
            this.KeyDown += GameForm_KeyDown;
            hook.KeyDown += OnHookKeyDown;
            hook.KeyUp   += OnHookKeyUp;
            this.FormClosed += (s, e) =>
            {
                hook.KeyDown -= OnHookKeyDown;
                hook.KeyUp   -= OnHookKeyUp;
            };
        }

        private void OnHookKeyDown(object sender, Keys key)
        {
            if (key == TrayAppContext.KeyLeft)  keyLeftHeld  = true;
            if (key == TrayAppContext.KeyRight) keyRightHeld = true;

            if (gameOver) return; // en game over solo el timer de hold reinicia

            if (key == TrayAppContext.KeyLeft)
                playerLane = Math.Max(0, playerLane - 1);
            if (key == TrayAppContext.KeyRight)
                playerLane = Math.Min(lanes - 1, playerLane + 1);
        }

        private void OnHookKeyUp(object sender, Keys key)
        {
            if (key == TrayAppContext.KeyLeft)  { keyLeftHeld  = false; bothHeldTicks = 0; }
            if (key == TrayAppContext.KeyRight) { keyRightHeld = false; bothHeldTicks = 0; }
        }

        private void GameForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (gameOver)
            {
                if (e.KeyCode == Keys.Space)
                {
                    RestartGame();
                }
                return;
            }
            // Flechas y A/D como alternativa de teclado normal
            if (e.KeyCode == Keys.Left)
                playerLane = Math.Max(0, playerLane - 1);
            if (e.KeyCode == Keys.Right)
                playerLane = Math.Min(lanes - 1, playerLane + 1);
        }

        // ── Generación de filas ───────────────────────────────────
        // Genera 'count' filas nuevas en la cola, cada una garantizando 1 carril libre
        private void SpawnRows(int count)
        {
            for (int r = 0; r < count; r++)
            {
                // Espacio variable entre filas: entre 1.5 y 3.5 celdas
                int gap = gridSize + rand.Next(gridSize / 2, gridSize * 3);
                nextSpawnY -= gap;

                // Elegir carril libre: evitar repetir los últimos FREE_HISTORY
                var forbiddenFree = new HashSet<int>(freeLaneHistory);
                var freeCandidates = new List<int>();
                for (int c = 0; c < lanes; c++)
                    if (!forbiddenFree.Contains(c)) freeCandidates.Add(c);
                if (freeCandidates.Count == 0)
                    freeCandidates.AddRange(Enumerable.Range(0, lanes)); // fallback

                int freeLane = freeCandidates[rand.Next(freeCandidates.Count)];

                // Registrar en historial
                freeLaneHistory.Enqueue(freeLane);
                if (freeLaneHistory.Count > FREE_HISTORY) freeLaneHistory.Dequeue();

                // Número de obstáculos en esta fila: 1 o 2 (nunca todos los carriles)
                int count2 = rand.Next(0, 3) == 0 ? 1 : 2; // 33% solo 1, 66% dos
                var blocked = new List<int>();
                for (int c = 0; c < lanes; c++)
                    if (c != freeLane) blocked.Add(c);
                // Si solo queremos 1 obstáculo, descartamos uno de los bloqueados
                if (count2 == 1) blocked.RemoveAt(rand.Next(blocked.Count));

                foreach (int lane in blocked)
                    obstacles.Add(new Obstacle { Lane = lane, Y = nextSpawnY, RowId = nextRowId });
            nextRowId++;
            }
        }

        private void UpdateGame()
        {
            // Lógica de reinicio con A+B mantenidos
            if (keyLeftHeld && keyRightHeld)
            {
                bothHeldTicks++;
                if (bothHeldTicks >= HOLD_TICKS_RESTART)
                {
                    bothHeldTicks = 0;
                    keyLeftHeld = keyRightHeld = false;
                    RestartGame();
                    Invalidate();
                    return;
                }
            }
            else
            {
                bothHeldTicks = 0;
            }

            if (gameOver)
            {
                Invalidate();
                return;
            }

            // Mover obstáculos, nextSpawnY y detectar colisiones
            nextSpawnY += obstacleSpeed; // avanza con la corriente
            int m = HitMargin;
            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var obs = obstacles[i];
                obs.Y += obstacleSpeed;
                obstacles[i] = obs;

                // Salió por abajo → eliminar y contar la fila solo una vez
                if (obs.Y > ClientSize.Height)
                {
                    obstacles.RemoveAt(i);
                    if (scoredRows.Add(obs.RowId)) // Add devuelve true si era nuevo
                    {
                        score++;
                        if (score % LEVEL_EVERY == 0 && speedFloat < SPEED_MAX)
                            speedFloat = Math.Min(SPEED_MAX, speedFloat + SPEED_STEP);
                    }
                    continue;
                }

                // Colisión con hitbox del sprite
                if (obs.Lane == playerLane &&
                    (playerY + m)  < (obs.Y + gridSize - m) &&
                    (obs.Y   + m)  < (playerY + gridSize - m))
                {
                    gameOver = true;
                }
            }

            // Generar nuevas filas cuando el frente del pipeline se acerca
            if (nextSpawnY > -ClientSize.Height)
                SpawnRows(4);

            Invalidate();
        }

        // ── Dibujo retro LCD ───────────────────────────────────────
        // Un "macro-pixel": cuadro exterior relleno → anillo vacío → centro relleno
        private void DrawMacroPixel(Graphics g, int x, int y, Color ink)
        {
            using var b1 = new SolidBrush(ink);
            using var b0 = new SolidBrush(LCD_BG);
            g.FillRectangle(b1, x,     y,     CELL,     CELL);      // exterior
            g.FillRectangle(b0, x + 2, y + 2, CELL - 4, CELL - 4); // anillo vacío
            g.FillRectangle(b1, x + 3, y + 3, CELL - 6, CELL - 6); // centro
        }

        private void DrawSprite(Graphics g, bool[,] spr, int laneX, int topY, Color ink)
        {
            int totalPx = SP * CELL;
            int ox = laneX + (gridSize - totalPx) / 2;
            int oy = topY  + (gridSize - totalPx) / 2;
            for (int r = 0; r < SP; r++)
                for (int c = 0; c < SP; c++)
                    if (spr[r, c])
                        DrawMacroPixel(g, ox + c * CELL, oy + r * CELL, ink);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(LCD_BG);

            // Separadores de carril: línea punteada retro
            for (int lane = 1; lane < lanes; lane++)
            {
                int lx = lane * gridSize - 2;
                for (int dy = 4; dy < ClientSize.Height; dy += CELL * 2)
                    DrawMacroPixel(g, lx, dy, LCD_DARK);
            }

            // Obstáculos (tanques enemigos)
            foreach (var obs in obstacles)
                DrawSprite(g, SPR_ENEMY, obs.Lane * gridSize, obs.Y, LCD_INK);

            // Jugador o explosión post-colisión
            DrawSprite(g, gameOver ? SPR_BOOM : SPR_PLAYER,
                       playerLane * gridSize, playerY, LCD_INK);

            // Score y nivel
            using var sb = new SolidBrush(LCD_HI);
            g.DrawString($"SCORE {score:D4}", LCD_FONT, sb, 8, 8);
            using var sdark = new SolidBrush(LCD_INK);
            g.DrawString($"LVL {Level:D2}", LCD_FONT, sdark, ClientSize.Width - 82, 8);

            // GAME OVER
            if (gameOver)
            {
                int secsLeft = Math.Max(1, (HOLD_TICKS_RESTART - bothHeldTicks) / 10 + 1);
                string hint = (keyLeftHeld && keyRightHeld)
                    ? $"REINICIO en {secsLeft}s..."
                    : "[ A+B = REINICIAR ]";
                using var red = new SolidBrush(LCD_INK);
                using var yel = new SolidBrush(LCD_HI);
                g.DrawString("GAME OVER", new Font("Consolas", 20, FontStyle.Bold),
                             red, 18, ClientSize.Height / 2 - 70);
                g.DrawString($"SCORE {score:D4}  LVL {Level:D2}", LCD_FONT, yel,
                             8, ClientSize.Height / 2 - 20);
                g.DrawString(hint, LCD_FONT, yel, 8, ClientSize.Height / 2 + 18);
            }
        }

        private void RestartGame()
        {
            score = 0;
            speedFloat = SPEED_START;
            gameOver = false;
            playerLane = lanes / 2;
            obstacles.Clear();
            scoredRows.Clear();
            freeLaneHistory.Clear();
            nextSpawnY = 0;
            nextRowId  = 0;
            SpawnRows(8);
        }
    }
}
