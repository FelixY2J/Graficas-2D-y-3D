using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Media;
 
namespace EsferaGong
{
    public partial class Form1 : Form
    {
        // Péndulo 
        private float anclaX;                  // punto fijo del hilo (X)
        private const float anclaY = 40f;      // punto fijo del hilo (Y)
        private const float largoHilo = 200f;  // longitud del hilo
        private const float radioEsfera = 22f;
 
        // Ángulo actual y velocidad angular
        private float angulo = -0.3f;          // radianes (0 = vertical)
        private float velocidadAngular = 0f;
        private const float amortiguacion = 0.97f;
        private const float gravedad = 0.004f; // "gravedad" escalada al timer
        private const float impulso = 0.03f;   // empuje por tecla A/D
 
        // Gong
        private const float gongX = 300f;
        private const float gongY = 220f;
        private const float gongRW = 28f;      // semi-eje horizontal del gong
        private const float gongRH = 80f;      // semi-eje vertical del gong
        private const float gongGrosor = 14f;  // ancho del aro
        private const float gongBulgeR = 20f;  // radio del abultamiento central
 
        // Golpe / vibración
        private int vibracionTicks = 0;
        private const int vibracionDuracion = 18; // frames que dura el efecto
        private float vibracionOffset = 0f;
 
        // Sonido 
        private SoundPlayer reproductor;
 
        // Teclas 
        private bool teclaA = false;
        private bool teclaD = false;
 
        // ── Timer ─
        private System.Windows.Forms.Timer timer;
 
        public Form1()
        {
            this.Text = "Gong Péndulo";
            this.Width = 800;
            this.Height = 520;
            this.DoubleBuffered = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 18, 28);
 
            anclaX = this.ClientSize.Width * 0.28f; // ligeramente a la izquierda
 
            // Sonido
            try { reproductor = new SoundPlayer("gong.wav"); }
            catch { }
 
            // Timer ~50 fps
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 20;
            timer.Tick += Loop;
            timer.Start();
 
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.A) teclaA = true;
                if (e.KeyCode == Keys.D) teclaD = true;
            };
            this.KeyUp += (s, e) =>
            {
                if (e.KeyCode == Keys.A) teclaA = false;
                if (e.KeyCode == Keys.D) teclaD = false;
            };
 
            this.Resize += (s, e) =>
            {
                anclaX = this.ClientSize.Width * 0.28f;
            };
        }
 
        // ── LÓGICA ────
        private void Loop(object sender, EventArgs e)
        {
            // Física de péndulo simple
            if (teclaA) velocidadAngular -= impulso;
            if (teclaD) velocidadAngular += impulso;
 
            // Aceleración gravitatoria: a = -(g/L)*sin(θ)  (simplificado)
            velocidadAngular += -gravedad * (float)Math.Sin(angulo);
            velocidadAngular *= amortiguacion;
            angulo += velocidadAngular;
 
            // Posición de la esfera
            float esferaX = anclaX + largoHilo * (float)Math.Sin(angulo);
            float esferaY = anclaY  + largoHilo * (float)Math.Cos(angulo);
 
            // Detección de colisión con el gong 
            // Usamos la distancia al borde izquierdo del aro del gong
            float bordeGongX = gongX - gongRW - gongGrosor;
            float distY = esferaY - gongY;
 
            bool dentroRangoY = Math.Abs(distY) < (gongRH + radioEsfera);
            bool toca = esferaX + radioEsfera >= bordeGongX &&
                        esferaX - radioEsfera <= gongX + gongRW + gongGrosor &&
                        dentroRangoY;
 
            if (toca && velocidadAngular > 0.015f && vibracionTicks == 0)
            {
                // Rebote suave
                velocidadAngular = -velocidadAngular * 0.55f;
                vibracionTicks = vibracionDuracion;
 
                try { reproductor?.Play(); } catch { }
            }
 
            // Mantener esfera dentro de límites horizontales
            float angMax = (float)Math.Asin(Math.Min(1, (this.ClientSize.Width - radioEsfera - anclaX) / largoHilo));
            float angMin = (float)Math.Asin(Math.Min(1, (anclaX - radioEsfera) / largoHilo));
            if (angulo >  angMax) { angulo =  angMax; velocidadAngular = -Math.Abs(velocidadAngular) * 0.5f; }
            if (angulo < -angMin) { angulo = -angMin; velocidadAngular =  Math.Abs(velocidadAngular) * 0.5f; }
 
            // Vibración
            if (vibracionTicks > 0)
            {
                vibracionTicks--;
                float t = (float)vibracionTicks / vibracionDuracion;
                vibracionOffset = (float)(Math.Sin(vibracionTicks * 1.8f) * 5f * t);
            }
            else vibracionOffset = 0f;
 
            this.Invalidate();
        }
 
        // PINTADO
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
 
            // Posición actual de la esfera
            float esferaX = anclaX + largoHilo * (float)Math.Sin(angulo);
            float esferaY = anclaY  + largoHilo * (float)Math.Cos(angulo);
 
            DibujarSoporteHilo(g);
            DibujarHilo(g, esferaX, esferaY);
            DibujarEsfera(g, esferaX, esferaY);
            DibujarGong(g);
            DibujarInstrucciones(g);
        }
 
        private void DibujarSoporteHilo(Graphics g)
        {
            // Pequeño gancho/soporte en el techo
            float sx = anclaX;
            float sy = anclaY;
            using (Pen p = new Pen(Color.FromArgb(180, 160, 120), 3))
            {
                g.DrawLine(p, sx, 0, sx, sy);
                g.DrawEllipse(p, sx - 4, sy - 4, 8, 8);
            }
        }
 
        private void DibujarHilo(Graphics g, float ex, float ey)
        {
            using (Pen p = new Pen(Color.FromArgb(210, 190, 140), 1.5f))
                g.DrawLine(p, anclaX, anclaY, ex, ey);
        }
 
        private void DibujarEsfera(Graphics g, float cx, float cy)
        {
            float r = radioEsfera;
            RectangleF rect = new RectangleF(cx - r, cy - r, r * 2, r * 2);
 
            // Sombra suave
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - r, cy - r + 4, r * 2, r * 2);
                using (PathGradientBrush sombra = new PathGradientBrush(path))
                {
                    sombra.CenterColor = Color.FromArgb(60, 0, 0, 0);
                    sombra.SurroundColors = new[] { Color.Transparent };
                    g.FillEllipse(sombra, cx - r, cy - r + 4, r * 2, r * 2);
                }
            }
 
            // Cuerpo de la esfera: gradiente radial
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (PathGradientBrush grad = new PathGradientBrush(path))
                {
                    grad.CenterPoint = new PointF(cx - r * 0.3f, cy - r * 0.3f);
                    grad.CenterColor = Color.FromArgb(255, 210, 180, 100);
                    grad.SurroundColors = new[] { Color.FromArgb(255, 90, 60, 10) };
                    g.FillEllipse(grad, rect);
                }
            }
 
            // Brillo especular
            RectangleF brillo = new RectangleF(cx - r * 0.55f, cy - r * 0.62f, r * 0.6f, r * 0.4f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(brillo);
                using (PathGradientBrush b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(200, 255, 255, 230);
                    b.SurroundColors = new[] { Color.Transparent };
                    g.FillEllipse(b, brillo);
                }
            }
        }
 
        private void DibujarGong(Graphics g)
        {
            float ox = gongX + vibracionOffset;
            float oy = gongY;
 
            // Soporte superior
            using (Pen p = new Pen(Color.FromArgb(100, 130, 60), 3))
            {
                g.DrawLine(p, ox, 0, ox, oy - gongRH - 10);
            }
 
            // Aro del gong (elipse gruesa)
            // Se dibuja como dos elipses concéntricas rellenas
            float rw = gongRW + gongGrosor;
            float rh = gongRH + gongGrosor;
 
            // Gradiente lateral para dar sensación de profundidad cilíndrica
            RectangleF rectOuter = new RectangleF(ox - rw, oy - rh, rw * 2, rh * 2);
            using (LinearGradientBrush grad = new LinearGradientBrush(
                rectOuter,
                Color.FromArgb(255, 210, 170, 40),
                Color.FromArgb(255, 120, 80, 10),
                LinearGradientMode.Horizontal))
            {
                g.FillEllipse(grad, rectOuter);
            }
 
            // Hueco interior (color de fondo)
            RectangleF rectInner = new RectangleF(ox - gongRW, oy - gongRH, gongRW * 2, gongRH * 2);
            using (LinearGradientBrush grad = new LinearGradientBrush(
                rectInner,
                Color.FromArgb(255, 150, 110, 20),
                Color.FromArgb(255, 60, 40, 5),
                LinearGradientMode.Horizontal))
            {
                g.FillEllipse(grad, rectInner);
            }
 
            // Abultamiento central (boton del gong)
            float bx = ox;
            float by = oy;
            float br = gongBulgeR + (vibracionTicks > 0 ? 2f : 0f);
            RectangleF rectBulge = new RectangleF(bx - br, by - br * 0.7f, br * 2, br * 1.4f);
 
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rectBulge);
                using (PathGradientBrush grad = new PathGradientBrush(path))
                {
                    grad.CenterPoint = new PointF(bx - br * 0.2f, by - br * 0.3f);
                    grad.CenterColor = vibracionTicks > 0
                        ? Color.FromArgb(255, 255, 240, 120)
                        : Color.FromArgb(255, 235, 200, 80);
                    grad.SurroundColors = new[] { Color.FromArgb(255, 130, 90, 10) };
                    g.FillEllipse(grad, rectBulge);
                }
            }
 
            // Brillo del botón
            RectangleF brilloBulge = new RectangleF(bx - br * 0.5f, by - br * 0.55f, br * 0.6f, br * 0.4f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(brilloBulge);
                using (PathGradientBrush b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(180, 255, 255, 200);
                    b.SurroundColors = new[] { Color.Transparent };
                    g.FillEllipse(b, brilloBulge);
                }
            }
 
            // Borde del aro
            using (Pen p = new Pen(Color.FromArgb(255, 100, 70, 5), 1.5f))
            {
                g.DrawEllipse(p, rectOuter);
                g.DrawEllipse(p, rectInner);
            }
 
            // Ondas de vibración
            if (vibracionTicks > 0)
            {
                float alpha = (float)vibracionTicks / vibracionDuracion * 160;
                int ondasCount = 3;
                for (int i = 0; i < ondasCount; i++)
                {
                    float expand = (vibracionDuracion - vibracionTicks) * 1.8f + i * 12f;
                    float a2 = Math.Max(0, alpha - i * 40);
                    using (Pen p = new Pen(Color.FromArgb((int)a2, 255, 220, 80), 1.5f))
                    {
                        g.DrawEllipse(p,
                            ox - rw - expand,
                            oy - rh - expand * 0.5f,
                            (rw + expand) * 2,
                            (rh + expand * 0.5f) * 2);
                    }
                }
            }
        }
 
        private void DibujarInstrucciones(Graphics g)
        {
            using (Font f = new Font("Consolas", 9f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(130, 200, 200, 200)))
            {
                g.DrawString("A ← columpio izquierda    D → columpio derecha", f, b, 10, this.ClientSize.Height - 28);
            }
        }
    }
}