using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using GraphicRedaktor.Enums;
using GraphicRedaktor.Figures;
using GraphicRedaktor.Services;

namespace GraphicRedaktor
{
    public partial class MainForm : Form
    {
        public enum ToolType { None, Select, Rectangle, Ellipse, Line, Polygon }

        private ToolType currentTool = ToolType.None;
        private DrawingShape currentShape;
        private DrawingShape selectedShape;
        private PolygonShape currentPolygon;

        private Point startPoint;
        private Point dragStartPoint;
        private bool isPanning = false;
        private Point panStartPoint;
        private PointF panStartOffset;

        private bool isDrawing = false;
        private bool isDragging = false;
        private bool isJustSelecting = false;
        private float currentZoom = 1.0f;
        private PointF zoomCenter = new PointF(0, 0);
        private Matrix transformMatrix = new Matrix();
        private List<DrawingShape> shapes = new List<DrawingShape>();
        private Stack<List<DrawingShape>> undoStack = new Stack<List<DrawingShape>>();
        private Stack<List<DrawingShape>> redoStack = new Stack<List<DrawingShape>>();
        private List<Point> polygonPoints = new List<Point>();

        private const int MAX_STEPS = 6;

        private Color currentFillColor = Color.Transparent;
        private Color currentStrokeColor = Color.Black;
        private float currentOpacity = 1.0f;
        private UndoRedoService undoRedoService = new UndoRedoService();
        public MainForm()
        {
            InitializeComponent();
            InitializeEvents();
            ResetAllTransformations();
            UpdateToolButtons();
            zoomCenter = new PointF(canvas.Width / 2, canvas.Height / 2);
            UpdateTransformMatrix();
            UpdateZoomDisplay();
            SaveState();
        }

        private void InitializeEvents()
        {
            // Убедимся, что все элементы инициализированы перед подпиской на события
            if (btnSelect == null || cmbFillColor == null) return;

            // Подписка на события кнопок
            btnSelect.Click += (s, e) => ToggleTool(ToolType.Select);
            btnRectangle.Click += (s, e) => ToggleTool(ToolType.Rectangle);
            btnEllipse.Click += (s, e) => ToggleTool(ToolType.Ellipse);
            btnLine.Click += (s, e) => ToggleTool(ToolType.Line);
            btnPolygon.Click += (s, e) => ToggleTool(ToolType.Polygon);
            btnZoomIn.Click += (s, e) => Zoom(1.2f);
            btnZoomOut.Click += (s, e) => Zoom(0.8f);
            btnZoomReset.Click += (s, e) => ResetZoom();
            canvas.MouseWheel += Canvas_MouseWheel;
            btnResizeCanvas.Click += (s, e) => ShowResizeDialog();
            btnUndo.Click += (s, e) => { CompletePolygonIfDrawing(); Undo(); };
            btnRedo.Click += (s, e) => { CompletePolygonIfDrawing(); Redo(); };
            btnSave.Click += (s, e) => { CompletePolygonIfDrawing(); SaveVectorImage(); };
            btnOpen.Click += (s, e) => { CompletePolygonIfDrawing(); OpenVectorImage(); };
            btnClear.Click += (s, e) => ClearCanvas();

            // События комбобоксов - проверяем SelectedItem на null
            cmbFillColor.SelectedIndexChanged += (s, e) =>
            {
                CompletePolygonIfDrawing();
                if (cmbFillColor.SelectedItem != null)
                {
                    currentFillColor = GetColorFromString(cmbFillColor.SelectedItem.ToString());
                    if (selectedShape != null)
                    {
                        selectedShape.FillColor = currentFillColor;
                        canvas.Invalidate();
                        SaveState();
                    }
                }
            };

            cmbStrokeColor.SelectedIndexChanged += (s, e) =>
            {
                CompletePolygonIfDrawing();
                if (cmbStrokeColor.SelectedItem != null)
                {
                    currentStrokeColor = GetColorFromString(cmbStrokeColor.SelectedItem.ToString());
                    if (selectedShape != null)
                    {
                        selectedShape.StrokeColor = currentStrokeColor;
                        canvas.Invalidate();
                        SaveState();
                    }
                }
            };

            // Событие трекбара
            trackBarOpacity.Scroll += (s, e) =>
            {
                CompletePolygonIfDrawing();
                currentOpacity = trackBarOpacity.Value / 100f;
                if (selectedShape != null)
                {
                    selectedShape.Opacity = currentOpacity;
                    canvas.Invalidate();
                    SaveState();
                }
            };

            // События канваса
            canvas.MouseDown += Canvas_MouseDown;
            canvas.MouseMove += Canvas_MouseMove;
            canvas.MouseUp += Canvas_MouseUp;
            canvas.MouseLeave += Canvas_MouseLeave;
            canvas.Paint += Canvas_Paint;

            // События формы
            this.KeyDown += Form1_KeyDown;
        }

        private Color GetColorFromString(string colorName)
        {
            switch (colorName.ToLower())
            {
                case "transparent": return Color.Transparent;
                case "red": return Color.Red;
                case "blue": return Color.Blue;
                case "green": return Color.Green;
                case "yellow": return Color.Yellow;
                case "purple": return Color.Purple;
                case "white": return Color.White;
                case "gray": return Color.Gray;
                case "black":
                default: return Color.Black;
            }
        }
        private void ShowResizeDialog()
        {
            using (var dialog = new Form())
            {
                dialog.Text = "Изменение размера холста";
                dialog.Size = new Size(300, 200);
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;

                var lblWidth = new Label { Text = "Ширина:", Location = new Point(20, 20), Size = new Size(60, 20) };
                var numWidth = new NumericUpDown
                {
                    Location = new Point(90, 20),
                    Size = new Size(80, 20),
                    Minimum = 100,
                    Maximum = 5000,
                    Value = canvas.Width
                };

                var lblHeight = new Label { Text = "Высота:", Location = new Point(20, 50), Size = new Size(60, 20) };
                var numHeight = new NumericUpDown
                {
                    Location = new Point(90, 50),
                    Size = new Size(80, 20),
                    Minimum = 100,
                    Maximum = 5000,
                    Value = canvas.Height
                };

                var btnOk = new Button { Text = "OK", Location = new Point(60, 100), Size = new Size(75, 30) };
                var btnCancel = new Button { Text = "Отмена", Location = new Point(150, 100), Size = new Size(75, 30) };

                btnOk.Click += (s, e) => {
                    ResizeCanvas((int)numWidth.Value, (int)numHeight.Value);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };

                btnCancel.Click += (s, e) => {
                    dialog.DialogResult = DialogResult.Cancel;
                    dialog.Close();
                };

                dialog.Controls.AddRange(new Control[] { lblWidth, numWidth, lblHeight, numHeight, btnOk, btnCancel });

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    // Размер изменен
                }
            }
        }

        private void ResizeCanvas(int width, int height)
        {
            // Сохраняем текущее состояние перед изменением размера
            SaveState();

            // Изменяем размер канваса
            canvas.Size = new Size(width, height);

            // Центрируем фигуры если нужно
            CenterShapes();

            canvas.Invalidate();
            statusLabel.Text = $"Размер холста: {width} x {height}";
        }

        private void CenterShapes()
        {
            if (shapes.Count == 0) return;

            // Находим bounding box всех фигур
            var allPoints = new List<Point>();
            foreach (var shape in shapes)
            {
                if (shape is RectangleShape rect)
                    allPoints.AddRange(new[] {
                new Point((int)rect.Bounds.Left, (int)rect.Bounds.Top),
                new Point((int)rect.Bounds.Right, (int)rect.Bounds.Bottom)
            });
                else if (shape is LineShape line)
                    allPoints.AddRange(new[] { line.StartPoint, line.EndPoint });
                // Добавь другие типы фигур по необходимости
            }

            if (allPoints.Count == 0) return;

            int minX = allPoints.Min(p => p.X);
            int maxX = allPoints.Max(p => p.X);
            int minY = allPoints.Min(p => p.Y);
            int maxY = allPoints.Max(p => p.Y);

            int centerX = (minX + maxX) / 2;
            int centerY = (minY + maxY) / 2;

            int canvasCenterX = canvas.Width / 2;
            int canvasCenterY = canvas.Height / 2;

            int deltaX = canvasCenterX - centerX;
            int deltaY = canvasCenterY - centerY;

            // Перемещаем все фигуры в центр
            foreach (var shape in shapes)
            {
                shape.Move(deltaX, deltaY);
            }
        }
        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            e.Graphics.Transform = transformMatrix;

            foreach (var shape in shapes)
            {
                shape.Draw(e.Graphics);
            }

            // Рисуем текущую фигуру (если есть)
            if (isDrawing && currentShape != null)
            {
                currentShape.Draw(e.Graphics);
            }

            // Рисуем текущий многоугольник (если есть)
            if (isDrawing && currentTool == ToolType.Polygon && currentPolygon != null)
            {
                currentPolygon.Draw(e.Graphics);
            }

            if (selectedShape != null)
            {
                selectedShape.DrawSelection(e.Graphics);
            }
        }
        private PointF ScreenToWorld(Point screenPoint)
        {
            try
            {
                PointF[] points = new PointF[] { screenPoint };
                if (transformMatrix != null)
                {
                    Matrix inverse = transformMatrix.Clone();
                    inverse.Invert();
                    inverse.TransformPoints(points);
                }
                return points[0];
            }
            catch
            {
                // Если матрица не обратима, возвращаем исходные координаты
                return screenPoint;
            }
        }
        private void Canvas_MouseDown(object sender, MouseEventArgs e)
        {
            PointF worldPoint = ScreenToWorld(e.Location);
            Point roundedPoint = new Point((int)worldPoint.X, (int)worldPoint.Y);
            if (currentTool == ToolType.Select)
            {
                // Логика выделения - проверяем с конца списка (верхние фигуры)
                selectedShape = shapes.LastOrDefault(shape => shape.Contains(roundedPoint));
                if (selectedShape != null)
                {
                    isJustSelecting = true;
                    dragStartPoint = roundedPoint;
                    isDragging = true;
                    canvas.Invalidate();
                }
                else
                {
                    DeselectShape();
                }
            }
            else if (currentTool == ToolType.Polygon)
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (!isDrawing)
                    {
                        StartPolygon(roundedPoint);
                    }
                    else
                    {
                        AddPolygonPoint(roundedPoint);
                    }
                    canvas.Invalidate();
                }
                else if (e.Button == MouseButtons.Right && isDrawing)
                {
                    CompletePolygon();
                }
            }
            else if (currentTool != ToolType.None && e.Button == MouseButtons.Left)
            {
                StartDrawing(roundedPoint);
            }
            if (e.Button == MouseButtons.Right && selectedShape == null)
            {
                StartPanning(e.Location);
                return;
            }

        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            PointF worldPoint = ScreenToWorld(e.Location);
            Point roundedPoint = new Point((int)worldPoint.X, (int)worldPoint.Y);

            if (isDragging && selectedShape != null)
            {
                int deltaX = roundedPoint.X - dragStartPoint.X;
                int deltaY = roundedPoint.Y - dragStartPoint.Y;
                dragStartPoint = roundedPoint;
                canvas.Invalidate();
                selectedShape.Move(deltaX, deltaY);

                dragStartPoint = roundedPoint;
                canvas.Invalidate();
            }
            else if (isDrawing && currentShape != null && currentTool != ToolType.Polygon && e.Button == MouseButtons.Left)
            {
                UpdateShapeDimensions(roundedPoint);
                canvas.Invalidate();
            }
            else if (isDrawing && currentTool == ToolType.Polygon && currentPolygon != null && polygonPoints.Count > 0)
            {
                // Обновляем предпросмотр многоугольника
                var tempPoints = new List<Point>(polygonPoints) { roundedPoint };
                currentPolygon = new PolygonShape(tempPoints, currentFillColor, currentStrokeColor, currentOpacity);
                canvas.Invalidate();
            }
            if (isPanning)
            {
                PanCanvas(e.Location);
                return;
            }


            // Обновляем курсор при наведении
            if (!isPanning && !isDragging && !isDrawing)
            {
                if (selectedShape != null && selectedShape.Contains(roundedPoint))
                {
                    this.Cursor = Cursors.SizeAll;
                }
                else if  (e.Button == MouseButtons.Right && selectedShape == null)
                {
                    this.Cursor = Cursors.SizeAll; // Готов к панорамированию
                }
                else
                {
                    this.Cursor = Cursors.Default;
                }
            }
        }

        private void Canvas_MouseUp(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                isDragging = false;
                if (!isJustSelecting) SaveState();
                isJustSelecting = false;
            }
            else if (isDrawing && currentTool != ToolType.Polygon && e.Button == MouseButtons.Left)
            {
                FinishDrawing();
            }
            else if (e.Button == MouseButtons.Right && isPanning)
            {
                FinishPanning();
                return;
            }

        }
        private void Canvas_MouseWheel(object sender, MouseEventArgs e)
        {
            // Если выделена фигура и зажат Shift - меняем размер фигуры
            if (selectedShape != null && (ModifierKeys & Keys.Shift) == Keys.Shift)
            {
                ScaleSelectedShapeWithWheel(e.Delta);
                return;
            }

            // Иначе - обычный зум холста
            float zoomFactor = e.Delta > 0 ? 1.2f : 0.8f;
            PointF zoomPoint = e.Location;
            ZoomAt(zoomFactor, zoomPoint);
        }
        private void ScaleShapeFromPoint(DrawingShape shape, float scaleFactor, Point scaleOrigin)
        {
            if (shape == null) return;

            // Для разных типов фигур разная логика масштабирования от точки
            if (shape is RectangleShape rectShape)
            {
                ScaleRectangleFromPoint(rectShape, scaleFactor, scaleOrigin);
            }
            else if (shape is EllipseShape ellipseShape)
            {
                ScaleEllipseFromPoint(ellipseShape, scaleFactor, scaleOrigin);
            }
            else if (shape is LineShape lineShape)
            {
                ScaleLineFromPoint(lineShape, scaleFactor, scaleOrigin);
            }
            else if (shape is PolygonShape polyShape)
            {
                ScalePolygonFromPoint(polyShape, scaleFactor, scaleOrigin);
            }
            else
            {
                // Общая реализация для других фигур
                shape.Scale(
                    scaleFactor > 1 ? 10 : -10,
                    scaleFactor > 1 ? 10 : -10
                );
            }
        }

        private void ScaleSelectedShapeWithWheel(int wheelDelta)
        {
            if (selectedShape == null) return;

            // Определяем направление масштабирования
            bool scaleUp = wheelDelta > 0;
            float scaleFactor = scaleUp ? 1.05f : 0.95f; // 5% увеличение/уменьшение

            // Получаем позицию курсора для масштабирования от центра курсора
            PointF cursorWorldPos = ScreenToWorld(canvas.PointToClient(Cursor.Position));
            Point cursorPoint = new Point((int)cursorWorldPos.X, (int)cursorWorldPos.Y);

            // Сохраняем состояние ДО масштабирования
            var stateBefore = shapes.Select(shape => shape.Clone()).ToList();

            // Масштабируем фигуру относительно позиции курсора
            ScaleShapeFromPoint(selectedShape, scaleFactor, cursorPoint);

            // Проверяем валидность фигуры после масштабирования
            if (!selectedShape.IsValid())
            {
                // Восстанавливаем предыдущее состояние
                shapes = stateBefore;
                selectedShape = shapes.FirstOrDefault(shape => shape.IsSelected);
                statusLabel.Text = "Минимальный размер достигнут";
            }
            else
            {
                // Сохраняем состояние после успешного масштабирования
                SaveState();
                statusLabel.Text = $"Размер изменен: {(scaleUp ? "+" : "-")}5%";
            }

            canvas.Invalidate();
        }
        private void Zoom(float zoomFactor)
        {
            // Центр зума - центр холста
            PointF center = new PointF(canvas.Width / 2, canvas.Height / 2);
            ZoomAt(zoomFactor, center);
        }

        // Зум в конкретной точке
        private void ZoomAt(float zoomFactor, PointF zoomPoint)
        {
            float newZoom = currentZoom * zoomFactor;

            // Ограничиваем зум
            if (newZoom < 0.1f) newZoom = 0.1f;
            if (newZoom > 10.0f) newZoom = 10.0f;

            // ИСПРАВЬ: используй мировые координаты для вычисления
            PointF worldZoomPoint = ScreenToWorld(new Point((int)zoomPoint.X, (int)zoomPoint.Y));

            // Вычисляем смещение для сохранения позиции точки зумирования
            float zoomDelta = newZoom / currentZoom;
            zoomCenter.X = worldZoomPoint.X - (worldZoomPoint.X - zoomCenter.X) * zoomDelta;
            zoomCenter.Y = worldZoomPoint.Y - (worldZoomPoint.Y - zoomCenter.Y) * zoomDelta;

            currentZoom = newZoom;
            UpdateTransformMatrix();
            canvas.Invalidate();
            UpdateZoomDisplay();
        }
        // Сброс зума
        private void ResetZoom()
        {
            currentZoom = 1.0f;
            zoomCenter = new PointF(canvas.Width / 2, canvas.Height / 2);
            UpdateTransformMatrix();
            canvas.Invalidate();
            UpdateZoomDisplay();
        }

        // Обновление матрицы трансформации
        private void UpdateTransformMatrix()
        {
            transformMatrix = new Matrix();

            // Просто масштабируем и смещаем
            transformMatrix.Translate(zoomCenter.X, zoomCenter.Y);
            transformMatrix.Scale(currentZoom, currentZoom);
            transformMatrix.Translate(-zoomCenter.X, -zoomCenter.Y);
        }
        private void ResetAllTransformations()
        {
            currentZoom = 1.0f;
            zoomCenter = new PointF(canvas.Width / 2, canvas.Height / 2); // Центр холста
            transformMatrix = new Matrix();
            UpdateTransformMatrix();
            canvas.Invalidate();
        }
        // Обновление отображения зума
        private void UpdateZoomDisplay()
        {
            lblZoom.Text = $"{Math.Round(currentZoom * 100)}%";
            btnZoomReset.Text = $"{Math.Round(currentZoom * 100)}%";
        }

        private void StartPanning(Point startPoint)
        {
            isPanning = true;
            panStartPoint = startPoint; // ЭКРАННЫЕ координаты
            panStartOffset = new PointF(zoomCenter.X, zoomCenter.Y);

            this.Cursor = Cursors.SizeAll;
            canvas.Invalidate();
            statusLabel.Text = "Панорамирование - перемещайте холст ПКМ";
        }

        private void PanCanvas(Point currentPoint)
        {
            if (!isPanning) return;

            // Альтернативный способ - прямое смещение
            int deltaX = currentPoint.X - panStartPoint.X;
            int deltaY = currentPoint.Y - panStartPoint.Y;

            // Смещаем центр зума прямо (без преобразования)
            zoomCenter.X += deltaX;
            zoomCenter.Y += deltaY;

            UpdateTransformMatrix();
            canvas.Invalidate();
            panStartPoint = currentPoint;
        }
        private void FinishPanning()
        {
            isPanning = false;
                this.Cursor = Cursors.Default;
        }

        private void StartDrawing(Point position)
        {
            isDrawing = true;
            startPoint = position;

            switch (currentTool)
            {
                case ToolType.Rectangle:
                    currentShape = new RectangleShape(startPoint, currentFillColor, currentStrokeColor, currentOpacity);
                    break;
                case ToolType.Ellipse:
                    currentShape = new EllipseShape(startPoint, currentFillColor, currentStrokeColor, currentOpacity);
                    break;
                case ToolType.Line:
                    currentShape = new LineShape(startPoint, startPoint, currentStrokeColor, currentOpacity);
                    break;
            }
        }

        private void StartPolygon(Point position)
        {
            isDrawing = true;
            polygonPoints.Clear();
            polygonPoints.Add(position);
            currentPolygon = new PolygonShape(new List<Point> { position }, currentFillColor, currentStrokeColor, currentOpacity);
        }

        private void AddPolygonPoint(Point position)
        {
            polygonPoints.Add(position);
            currentPolygon = new PolygonShape(polygonPoints, currentFillColor, currentStrokeColor, currentOpacity);
        }

        private void CompletePolygon()
        {
            if (currentPolygon != null && polygonPoints.Count >= 3)
            {
                shapes.Add(currentPolygon);
                SaveState();
                canvas.Invalidate();
            }
            else if (polygonPoints.Count == 2)
            {
                // Если только 2 точки - создаем линию
                var line = new LineShape(polygonPoints[0], polygonPoints[1], currentStrokeColor, currentOpacity);
                shapes.Add(line);
                SaveState();
                canvas.Invalidate();
            }

            isDrawing = false;
            currentPolygon = null;
            polygonPoints.Clear();
        }

        private void UpdateShapeDimensions(Point position)
        {
            if (currentShape != null)
            {
                currentShape.UpdateDimensions(position);
            }
        }

        private void FinishDrawing()
        {
            if (currentShape != null && currentShape.IsValid())
            {
                shapes.Add(currentShape);
                SaveState();
            }
            isDrawing = false;
            currentShape = null;
            canvas.Invalidate();
        }

        private void ToggleTool(ToolType tool)
        {
            CompletePolygonIfDrawing();

            currentTool = currentTool == tool ? ToolType.None : tool;

            if (currentTool != ToolType.Select )
                DeselectShape();

            UpdateToolButtons();
            UpdateStatusText();

        }

        private void CompletePolygonIfDrawing()
        {
            if (isDrawing && currentTool == ToolType.Polygon && currentPolygon != null)
            {
                CompletePolygon();
            }
        }

        private void DeselectShape()
        {
            selectedShape = null;
            canvas.Invalidate();
        }

        private void UpdateToolButtons()
        {
            // Сбрасываем все кнопки
            btnSelect.BackColor = SystemColors.Control;
            btnRectangle.BackColor = SystemColors.Control;
            btnEllipse.BackColor = SystemColors.Control;
            btnLine.BackColor = SystemColors.Control;
            btnPolygon.BackColor = SystemColors.Control;

            // Подсвечиваем активную кнопку
            switch (currentTool)
            {
                case ToolType.Select:
                    btnSelect.BackColor = Color.LightBlue;
                    break;
                case ToolType.Rectangle:
                    btnRectangle.BackColor = Color.LightBlue;
                    break;
                case ToolType.Ellipse:
                    btnEllipse.BackColor = Color.LightBlue;
                    break;
                case ToolType.Line:
                    btnLine.BackColor = Color.LightBlue;
                    break;
                case ToolType.Polygon:
                    btnPolygon.BackColor = Color.LightBlue;
                    break;
            }
        }

        private void UpdateStatusText()
        {
            string toolText;
            switch (currentTool)
            {
                case ToolType.Select:
                    toolText = "Режим выделения - щелкните по фигуре для выделения";
                    break;
                case ToolType.Rectangle:
                    toolText = "Режим рисования прямоугольников - drag для создания";
                    break;
                case ToolType.Ellipse:
                    toolText = "Режим рисования эллипсов - drag для создания";
                    break;
                case ToolType.Line:
                    toolText = "Режим рисования линий - drag для создания";
                    break;
                case ToolType.Polygon:
                    toolText = "Режим рисования многоугольников - ЛКМ добавить точку, ПКМ завершить";
                    break;
                default:
                    toolText = "Выберите инструмент для начала рисования";
                    break;
            }

            statusLabel.Text = toolText;
        }

        private void SaveState()
        {
            if (isJustSelecting)
            {
                isJustSelecting = false;
                return;
            }

            undoRedoService.SaveCurrentState(ref shapes);
            UpdateUndoRedoButtons();
        }

        private void Undo()
        {
            CompletePolygonIfDrawing();
            undoRedoService.PerformUndo(ref shapes);
            DeselectShape();
            canvas.Invalidate();
            UpdateUndoRedoButtons();
        }

        private void Redo()
        {
            CompletePolygonIfDrawing();
            undoRedoService.PerformRedo(ref shapes);
            DeselectShape();
            canvas.Invalidate();
            UpdateUndoRedoButtons();
        }

        private void UpdateUndoRedoButtons()
        {
            btnUndo.Enabled = undoRedoService.CanUndo;
            btnRedo.Enabled = undoRedoService.CanRedo;
        }
        private void ClearCanvas()
        {
            try
            {
                // Завершаем все активные процессы рисования
                CompletePolygonIfDrawing();

                if (isDrawing)
                {
                    isDrawing = false;
                    currentShape = null;
                    currentPolygon = null;
                    polygonPoints.Clear();
                }

                if (isDragging)
                {
                    isDragging = false;
                    isJustSelecting = false;
                }

                if (isPanning)
                {
                    isPanning = false;
                    this.Cursor = Cursors.Default;
                }

                // Если нечего очищать
                if (shapes.Count == 0)
                {
                    statusLabel.Text = "Холст уже пустой";
                    return;
                }

                // Подтверждение
                var result = MessageBox.Show(
                    $"Очистить холст? Будет удалено {shapes.Count} фигур.",
                    "Очистка холста",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2
                );

                if (result == DialogResult.Yes)
                {
                    // Сохраняем для Undo
                    SaveState();

                    // Очищаем
                    int removedCount = shapes.Count;
                    shapes.Clear();
                    DeselectShape();

                    // Перерисовываем
                    canvas.Invalidate();

                    statusLabel.Text = $"Холст очищен. Удалено {removedCount} фигур";

                    // Обновляем кнопки Undo/Redo
                    UpdateUndoRedoButtons();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при очистке холста: {ex.Message}",
                               "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete && selectedShape != null)
            {
                shapes.Remove(selectedShape);
                SaveState();
                DeselectShape();
                canvas.Invalidate();
            }
            else if (e.KeyCode == Keys.Z && e.Control)
            {
                CompletePolygonIfDrawing();
                Undo();
            }
            else if (e.KeyCode == Keys.Y && e.Control)
            {
                CompletePolygonIfDrawing();
                Redo();
            }
            else if (e.KeyCode == Keys.O && e.Control)
            {
                CompletePolygonIfDrawing();
                OpenVectorImage();
            }
            else if (e.KeyCode == Keys.S && e.Control)
            {
                CompletePolygonIfDrawing();
                SaveVectorImage();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                DeselectShape();
            }
        }

        private void SaveVectorImage()
        {
            using (SaveFileDialog saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "Vector Drawing (*.vecdraw)|*.vecdraw|XML File (*.xml)|*.xml";
                saveDialog.DefaultExt = ".vecdraw";

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        SaveVectorToFile(saveDialog.FileName);
                        MessageBox.Show($"Векторный рисунок сохранен!\nФайл: {saveDialog.FileName}",
                                      "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при сохранении: {ex.Message}",
                                      "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OpenVectorImage()
        {
            using (OpenFileDialog openDialog = new OpenFileDialog())
            {
                openDialog.Filter = "Vector Drawing (*.vecdraw)|*.vecdraw|XML File (*.xml)|*.xml|Все файлы (*.*)|*.*";
                openDialog.DefaultExt = ".vecdraw";

                if (openDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        LoadVectorFromFile(openDialog.FileName);
                        MessageBox.Show($"Векторный рисунок загружен!\nФайл: {openDialog.FileName}",
                                      "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при загрузке: {ex.Message}",
                                      "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void SaveVectorToFile(string filePath)
        {
            using (var writer = XmlWriter.Create(filePath, new XmlWriterSettings { Indent = true }))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("VectorDrawing");
                writer.WriteAttributeString("Version", "1.0");
                writer.WriteAttributeString("CanvasWidth", canvas.Width.ToString());
                writer.WriteAttributeString("CanvasHeight", canvas.Height.ToString());

                foreach (var shape in shapes)
                {
                    shape.SaveToXml(writer);
                }

                writer.WriteEndElement();
                writer.WriteEndDocument();
            }
        }

        private void LoadVectorFromFile(string filePath)
        {
            shapes.Clear();

            var doc = new XmlDocument();
            doc.Load(filePath);

            var rootNode = doc.DocumentElement;
            if (rootNode?.Name != "VectorDrawing")
                throw new Exception("Неверный формат файла");

            foreach (XmlNode shapeNode in rootNode.ChildNodes)
            {
                if (shapeNode.Name == "Shape")
                {
                    var shape = DrawingShape.LoadFromXml(shapeNode);
                    if (shape != null)
                    {
                        shapes.Add(shape);
                    }
                }
            }

            undoStack.Clear();
            SaveState();
            canvas.Invalidate();
        }

        private void Canvas_MouseLeave(object sender, EventArgs e)
        {
            if (isDrawing && currentTool != ToolType.Polygon)
            {
                FinishDrawing();
            }
            else if (isDragging)
            {
                isDragging = false;
                if (!isJustSelecting) SaveState();
                isJustSelecting = false;
            }
        }

    private void ScaleRectangleFromPoint(RectangleShape rect, float scaleFactor, Point origin)
        {
            var bounds = rect.Bounds;

            // Масштабируем относительно точки
            float newWidth = Math.Max(1, bounds.Width * scaleFactor);
            float newHeight = Math.Max(1, bounds.Height * scaleFactor);

            // Вычисляем новые координаты с учетом точки масштабирования
            float newX = origin.X - (origin.X - bounds.X) * scaleFactor;
            float newY = origin.Y - (origin.Y - bounds.Y) * scaleFactor;

            rect.Bounds = new RectangleF(newX, newY, newWidth, newHeight);
        }

        private void ScaleEllipseFromPoint(EllipseShape ellipse, float scaleFactor, Point origin)
        {
            // Для эллипса аналогично прямоугольнику
            var bounds = ellipse.Bounds;

            float newWidth = Math.Max(1, bounds.Width * scaleFactor);
            float newHeight = Math.Max(1, bounds.Height * scaleFactor);

            float newX = origin.X - (origin.X - bounds.X) * scaleFactor;
            float newY = origin.Y - (origin.Y - bounds.Y) * scaleFactor;

            ellipse.Bounds = new RectangleF(newX, newY, newWidth, newHeight);
        }

        private void ScaleLineFromPoint(LineShape line, float scaleFactor, Point origin)
        {
            // Для линии масштабируем оба конца относительно точки
            line.StartPoint = ScalePoint(line.StartPoint, scaleFactor, origin);
            line.EndPoint = ScalePoint(line.EndPoint, scaleFactor, origin);
        }

        private void ScalePolygonFromPoint(PolygonShape poly, float scaleFactor, Point origin)
        {
            // Для многоугольника масштабируем все точки
            var newPoints = new List<Point>();
            foreach (var point in poly.Points)
            {
                newPoints.Add(ScalePoint(point, scaleFactor, origin));
            }
            poly.Points = newPoints;
        }
        private Point ScalePoint(Point point, float scaleFactor, Point origin)
        {
            return new Point(
                (int)(origin.X + (point.X - origin.X) * scaleFactor),
                (int)(origin.Y + (point.Y - origin.Y) * scaleFactor)
            );
        }

        private void btnResizeCanvas_Click(object sender, EventArgs e)
        {

        }

    }
}