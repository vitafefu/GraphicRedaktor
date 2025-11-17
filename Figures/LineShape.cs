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

    // Класс для линии
    public class LineShape : DrawingShape
    {
        public Point StartPoint { get; set; }
        public Point EndPoint { get; set; }

        public LineShape(Point startPoint, Point endPoint, Color strokeColor, float opacity)
        {
            StartPoint = startPoint;
            EndPoint = endPoint;
            StrokeColor = strokeColor;
            Opacity = opacity;
            FillColor = Color.Transparent;
        }

        public override void Draw(Graphics g)
        {
            using (var pen = CreatePen())
            {
                g.DrawLine(pen, StartPoint, EndPoint);
            }
        }

        public override void DrawSelection(Graphics g)
        {
            using (var selectionPen = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(selectionPen, StartPoint, EndPoint);

                // Рисуем маркеры на концах линии
                DrawEndpointMarker(g, StartPoint);
                DrawEndpointMarker(g, EndPoint);
            }
        }

        private void DrawEndpointMarker(Graphics g, Point point)
        {
            g.FillRectangle(Brushes.Red, point.X - 3, point.Y - 3, 6, 6);
            g.DrawRectangle(Pens.DarkRed, point.X - 3, point.Y - 3, 6, 6);
        }

        public override bool Contains(Point point)
        {
            // Проверка близости точки к линии
            float distance = DistanceToLine(point, StartPoint, EndPoint);
            return distance < 10f; // 10 пикселей - радиус попадания
        }

        private float DistanceToLine(Point point, Point lineStart, Point lineEnd)
        {
            float lineLength = Distance(lineStart, lineEnd);
            if (lineLength == 0) return Distance(point, lineStart);

            float t = Math.Max(0, Math.Min(1,
                ((point.X - lineStart.X) * (lineEnd.X - lineStart.X) +
                 (point.Y - lineStart.Y) * (lineEnd.Y - lineStart.Y)) / (lineLength * lineLength)));

            Point projection = new Point(
                (int)(lineStart.X + t * (lineEnd.X - lineStart.X)),
                (int)(lineStart.Y + t * (lineEnd.Y - lineStart.Y))
            );

            return Distance(point, projection);
        }

        private float Distance(Point p1, Point p2)
        {
            return (float)Math.Sqrt(Math.Pow(p2.X - p1.X, 2) + Math.Pow(p2.Y - p1.Y, 2));
        }

        public override void Move(int deltaX, int deltaY)
        {
            StartPoint = new Point(StartPoint.X + deltaX, StartPoint.Y + deltaY);
            EndPoint = new Point(EndPoint.X + deltaX, EndPoint.Y + deltaY);
        }

        public override void Scale(int deltaX, int deltaY)
        {
            float scaleFactor = 1.0f + (Math.Abs(deltaX) + Math.Abs(deltaY)) / 100f;
            if (deltaX + deltaY < 0) scaleFactor = 1.0f / scaleFactor;

            Point center = new Point(
                (StartPoint.X + EndPoint.X) / 2,
                (StartPoint.Y + EndPoint.Y) / 2
            );

            StartPoint = ScalePoint(StartPoint, center, scaleFactor);
            EndPoint = ScalePoint(EndPoint, center, scaleFactor);
        }

        private Point ScalePoint(Point point, Point center, float scaleFactor)
        {
            return new Point(
                (int)(center.X + (point.X - center.X) * scaleFactor),
                (int)(center.Y + (point.Y - center.Y) * scaleFactor)
            );
        }

        public override void UpdateDimensions(Point endPoint)
        {
            EndPoint = endPoint;
        }

        public override bool IsValid()
        {
            return Distance(StartPoint, EndPoint) > 5;
        }

        public override DrawingShape Clone()
        {
            return new LineShape(StartPoint, EndPoint, StrokeColor, Opacity);
        }

        public override void SaveToXml(XmlWriter writer)
        {
            writer.WriteStartElement("Shape");
            writer.WriteAttributeString("Type", "Line");
            writer.WriteAttributeString("X1", StartPoint.X.ToString());
            writer.WriteAttributeString("Y1", StartPoint.Y.ToString());
            writer.WriteAttributeString("X2", EndPoint.X.ToString());
            writer.WriteAttributeString("Y2", EndPoint.Y.ToString());
            writer.WriteAttributeString("StrokeColor", StrokeColor.Name);
            writer.WriteAttributeString("Opacity", Opacity.ToString("F2"));
            writer.WriteEndElement();
        }

        public static LineShape FromXml(XmlNode node)
        {
            var x1 = GetIntAttribute(node, "X1");
            var y1 = GetIntAttribute(node, "Y1");
            var x2 = GetIntAttribute(node, "X2");
            var y2 = GetIntAttribute(node, "Y2");

            return new LineShape(
                new Point(x1, y1),
                new Point(x2, y2),
                Color.Black,
                1.0f
            );
        }

        private static int GetIntAttribute(XmlNode node, string attributeName, int defaultValue = 0)
        {
            var value = node.Attributes?[attributeName]?.Value;
            return int.TryParse(value, out int result) ? result : defaultValue;
        }
    }

}
