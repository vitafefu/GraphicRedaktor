using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using static GraphicRedaktor.MainForm;

namespace GraphicRedaktor.Figures
{
    public abstract class DrawingShape
    {
        public Color FillColor { get; set; }
        public Color StrokeColor { get; set; }
        public float StrokeWidth { get; set; } = 2f;
        public float Opacity { get; set; } = 1.0f;
        public bool IsSelected { get; set; }

        public abstract void Draw(Graphics g);
        public abstract void DrawSelection(Graphics g);
        public abstract bool Contains(Point point);
        public abstract void Move(int deltaX, int deltaY);
        public abstract void Scale(int deltaX, int deltaY);
        public abstract void UpdateDimensions(Point endPoint);
        public abstract bool IsValid();
        public abstract DrawingShape Clone();
        public abstract void SaveToXml(XmlWriter writer);

        protected Color ApplyOpacity(Color color)
        {
            return Color.FromArgb((int)(Opacity * 255), color);
        }

        protected Pen CreatePen()
        {
            return new Pen(ApplyOpacity(StrokeColor), StrokeWidth);
        }

        protected Brush CreateFillBrush()
        {
            if (FillColor == Color.Transparent)
                return null;
            return new SolidBrush(ApplyOpacity(FillColor));
        }

        public static DrawingShape LoadFromXml(XmlNode node)
        {
            var type = node.Attributes?["Type"]?.Value;
            if (string.IsNullOrEmpty(type)) return null;

            try
            {
                DrawingShape shape = null;

                switch (type)
                {
                    case "Rectangle":
                        shape = RectangleShape.FromXml(node);
                        break;
                    case "Ellipse":
                        shape = EllipseShape.FromXml(node);
                        break;
                    case "Line":
                        shape = LineShape.FromXml(node);
                        break;
                    case "Polygon":
                        shape = PolygonShape.FromXml(node);
                        break;
                }

                // Общие свойства
                if (shape != null)
                {
                    var fillColor = node.Attributes?["FillColor"]?.Value;
                    if (!string.IsNullOrEmpty(fillColor))
                    {
                        shape.FillColor = Color.FromName(fillColor);
                    }

                    var strokeColor = node.Attributes?["StrokeColor"]?.Value;
                    if (!string.IsNullOrEmpty(strokeColor))
                    {
                        shape.StrokeColor = Color.FromName(strokeColor);
                    }

                    var opacity = node.Attributes?["Opacity"]?.Value;
                    if (!string.IsNullOrEmpty(opacity) && float.TryParse(opacity, out float opacityValue))
                    {
                        shape.Opacity = opacityValue;
                    }
                }

                return shape;
            }
            catch
            {
                return null;
            }
        }
    }
}
