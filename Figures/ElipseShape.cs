using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace GraphicRedaktor.Figures
{

    // Класс для эллипса
    public class EllipseShape : DrawingShape
    {
        public RectangleF Bounds { get; set; }

        public EllipseShape(Point startPoint, Color fillColor, Color strokeColor, float opacity)
        {
            Bounds = new RectangleF(startPoint.X, startPoint.Y, 0, 0);
            FillColor = fillColor;
            StrokeColor = strokeColor;
            Opacity = opacity;
        }

        public EllipseShape(RectangleF bounds, Color fillColor, Color strokeColor, float opacity)
        {
            Bounds = bounds;
            FillColor = fillColor;
            StrokeColor = strokeColor;
            Opacity = opacity;
        }

        public override void Draw(Graphics g)
        {
            using (var pen = CreatePen())
            using (var brush = CreateFillBrush())
            {
                if (brush != null)
                {
                    g.FillEllipse(brush, Bounds);
                }
                g.DrawEllipse(pen, Bounds);
            }
        }

        public override void DrawSelection(Graphics g)
        {
            using (var selectionPen = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
            {
                g.DrawEllipse(selectionPen, Bounds.X - 2, Bounds.Y - 2, Bounds.Width + 4, Bounds.Height + 4);
            }
        }

        public override bool Contains(Point point)
        {
            // Проверка попадания точки в эллипс
            float centerX = Bounds.X + Bounds.Width / 2;
            float centerY = Bounds.Y + Bounds.Height / 2;
            float radiusX = Bounds.Width / 2;
            float radiusY = Bounds.Height / 2;

            float normalizedX = (point.X - centerX) / radiusX;
            float normalizedY = (point.Y - centerY) / radiusY;

            return (normalizedX * normalizedX + normalizedY * normalizedY) <= 1.0f;
        }

        public override void Move(int deltaX, int deltaY)
        {
            Bounds = new RectangleF(Bounds.X + deltaX, Bounds.Y + deltaY, Bounds.Width, Bounds.Height);
        }

        public override void Scale(int deltaX, int deltaY)
        {
            float scaleFactor = 1.0f + (Math.Abs(deltaX) + Math.Abs(deltaY)) / 100f;
            if (deltaX + deltaY < 0) scaleFactor = 1.0f / scaleFactor;

            float newWidth = Math.Max(1, Bounds.Width * scaleFactor);
            float newHeight = Math.Max(1, Bounds.Height * scaleFactor);

            float centerX = Bounds.X + Bounds.Width / 2;
            float centerY = Bounds.Y + Bounds.Height / 2;

            Bounds = new RectangleF(
                centerX - newWidth / 2,
                centerY - newHeight / 2,
                newWidth,
                newHeight
            );
        }

        public override void UpdateDimensions(Point endPoint)
        {
            float x = Math.Min(Bounds.X, endPoint.X);
            float y = Math.Min(Bounds.Y, endPoint.Y);
            float width = Math.Abs(endPoint.X - Bounds.X);
            float height = Math.Abs(endPoint.Y - Bounds.Y);

            Bounds = new RectangleF(x, y, width, height);
        }

        public override bool IsValid()
        {
            return Bounds.Width > 5 && Bounds.Height > 5;
        }

        public override DrawingShape Clone()
        {
            return new EllipseShape(Bounds, FillColor, StrokeColor, Opacity);
        }

        public override void SaveToXml(XmlWriter writer)
        {
            writer.WriteStartElement("Shape");
            writer.WriteAttributeString("Type", "Ellipse");
            writer.WriteAttributeString("X", Bounds.X.ToString("F2"));
            writer.WriteAttributeString("Y", Bounds.Y.ToString("F2"));
            writer.WriteAttributeString("Width", Bounds.Width.ToString("F2"));
            writer.WriteAttributeString("Height", Bounds.Height.ToString("F2"));
            writer.WriteAttributeString("FillColor", FillColor.Name);
            writer.WriteAttributeString("StrokeColor", StrokeColor.Name);
            writer.WriteAttributeString("Opacity", Opacity.ToString("F2"));
            writer.WriteEndElement();
        }

        public static EllipseShape FromXml(XmlNode node)
        {
            var x = GetFloatAttribute(node, "X");
            var y = GetFloatAttribute(node, "Y");
            var width = GetFloatAttribute(node, "Width");
            var height = GetFloatAttribute(node, "Height");

            var bounds = new RectangleF(x, y, width, height);
            return new EllipseShape(bounds, Color.Black, Color.Black, 1.0f);
        }

        private static float GetFloatAttribute(XmlNode node, string attributeName, float defaultValue = 0)
        {
            var value = node.Attributes?[attributeName]?.Value;
            return float.TryParse(value, out float result) ? result : defaultValue;
        }
    }

}
