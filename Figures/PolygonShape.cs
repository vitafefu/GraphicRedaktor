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

    // Класс для многоугольника
    public class PolygonShape : DrawingShape
    {
        public List<Point> Points { get; set; } = new List<Point>();

        public PolygonShape(List<Point> points, Color fillColor, Color strokeColor, float opacity)
        {
            Points = new List<Point>(points);
            FillColor = fillColor;
            StrokeColor = strokeColor;
            Opacity = opacity;
        }

        public override void Draw(Graphics g)
        {
            if (Points.Count < 2) return;

            using (var pen = CreatePen())
            using (var brush = CreateFillBrush())
            {
                if (Points.Count == 2)
                {
                    // Если только 2 точки - рисуем линию
                    g.DrawLine(pen, Points[0], Points[1]);
                }
                else if (Points.Count >= 3)
                {
                    // Рисуем многоугольник
                    if (brush != null)
                    {
                        g.FillPolygon(brush, Points.ToArray());
                    }
                    g.DrawPolygon(pen, Points.ToArray());
                }
            }
        }

        public override void DrawSelection(Graphics g)
        {
            if (Points.Count < 2) return;

            using (var selectionPen = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
            {
                if (Points.Count == 2)
                {
                    g.DrawLine(selectionPen, Points[0], Points[1]);
                }
                else if (Points.Count >= 3)
                {
                    g.DrawPolygon(selectionPen, Points.ToArray());
                }

                // Рисуем маркеры на вершинах
                foreach (var point in Points)
                {
                    DrawVertexMarker(g, point);
                }
            }
        }

        private void DrawVertexMarker(Graphics g, Point point)
        {
            g.FillRectangle(Brushes.Red, point.X - 3, point.Y - 3, 6, 6);
            g.DrawRectangle(Pens.DarkRed, point.X - 3, point.Y - 3, 6, 6);
        }

        public override bool Contains(Point point)
        {
            if (Points.Count < 2) return false;

            // Проверяем попадание в bounding box
            var bounds = GetBounds();
            if (!bounds.Contains(point)) return false;

            // Для линии проверяем расстояние до отрезка
            if (Points.Count == 2)
            {
                return DistanceToLine(point, Points[0], Points[1]) < 10f;
            }

            // Для многоугольника используем алгоритм winding number
            return IsPointInPolygon(point, Points);
        }

        private Rectangle GetBounds()
        {
            if (Points.Count == 0) return Rectangle.Empty;

            int minX = Points.Min(p => p.X);
            int minY = Points.Min(p => p.Y);
            int maxX = Points.Max(p => p.X);
            int maxY = Points.Max(p => p.Y);

            return new Rectangle(minX, minY, maxX - minX, maxY - minY);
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

        private bool IsPointInPolygon(Point point, List<Point> polygon)
        {
            int windingNumber = 0;

            for (int i = 0; i < polygon.Count; i++)
            {
                Point current = polygon[i];
                Point next = polygon[(i + 1) % polygon.Count];

                if (current.Y <= point.Y)
                {
                    if (next.Y > point.Y && IsLeft(current, next, point) > 0)
                    {
                        windingNumber++;
                    }
                }
                else
                {
                    if (next.Y <= point.Y && IsLeft(current, next, point) < 0)
                    {
                        windingNumber--;
                    }
                }
            }

            return windingNumber != 0;
        }

        private int IsLeft(Point a, Point b, Point c)
        {
            return ((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y));
        }

        public override void Move(int deltaX, int deltaY)
        {
            for (int i = 0; i < Points.Count; i++)
            {
                Points[i] = new Point(Points[i].X + deltaX, Points[i].Y + deltaY);
            }
        }

        public override void Scale(int deltaX, int deltaY)
        {
            float scaleFactor = 1.0f + (Math.Abs(deltaX) + Math.Abs(deltaY)) / 100f;
            if (deltaX + deltaY < 0) scaleFactor = 1.0f / scaleFactor;

            Point center = GetCenter();

            for (int i = 0; i < Points.Count; i++)
            {
                Points[i] = new Point(
                    (int)(center.X + (Points[i].X - center.X) * scaleFactor),
                    (int)(center.Y + (Points[i].Y - center.Y) * scaleFactor)
                );
            }
        }

        private Point GetCenter()
        {
            if (Points.Count == 0) return Point.Empty;

            int sumX = Points.Sum(p => p.X);
            int sumY = Points.Sum(p => p.Y);

            return new Point(sumX / Points.Count, sumY / Points.Count);
        }

        public override void UpdateDimensions(Point endPoint)
        {
            // Для многоугольника добавляем новую точку
            if (Points.Count > 0)
            {
                Points[Points.Count - 1] = endPoint;
            }
        }

        public void AddPoint(Point point)
        {
            Points.Add(point);
        }

        public override bool IsValid()
        {
            if (Points.Count < 2) return false;

            // Для линии проверяем длину
            if (Points.Count == 2)
            {
                return Distance(Points[0], Points[1]) > 5;
            }

            // Для многоугольника проверяем площадь
            return CalculateArea() > 10;
        }

        private float CalculateArea()
        {
            if (Points.Count < 3) return 0;

            float area = 0;
            for (int i = 0; i < Points.Count; i++)
            {
                Point current = Points[i];
                Point next = Points[(i + 1) % Points.Count];
                area += (current.X * next.Y - next.X * current.Y);
            }

            return Math.Abs(area / 2);
        }

        public override DrawingShape Clone()
        {
            return new PolygonShape(Points, FillColor, StrokeColor, Opacity);
        }

        public override void SaveToXml(XmlWriter writer)
        {
            writer.WriteStartElement("Shape");
            writer.WriteAttributeString("Type", "Polygon");

            // Сохраняем точки в формате "x1,y1;x2,y2;..."
            var pointsString = string.Join(";", Points.Select(p => $"{p.X},{p.Y}"));
            writer.WriteAttributeString("Points", pointsString);

            writer.WriteAttributeString("FillColor", FillColor.Name);
            writer.WriteAttributeString("StrokeColor", StrokeColor.Name);
            writer.WriteAttributeString("Opacity", Opacity.ToString("F2"));
            writer.WriteEndElement();
        }

        public static PolygonShape FromXml(XmlNode node)
        {
            var pointsString = node.Attributes?["Points"]?.Value;
            var points = new List<Point>();

            if (!string.IsNullOrEmpty(pointsString))
            {
                var pointPairs = pointsString.Split(';');
                foreach (var pair in pointPairs)
                {
                    var coords = pair.Split(',');
                    if (coords.Length == 2 &&
                        int.TryParse(coords[0], out int x) &&
                        int.TryParse(coords[1], out int y))
                    {
                        points.Add(new Point(x, y));
                    }
                }
            }

            return new PolygonShape(points, Color.Black, Color.Black, 1.0f);
        }
    }
}
