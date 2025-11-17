using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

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

            var stateCopy = shapes.Select(shape => shape.Clone()).ToList();
            undoStack.Push(stateCopy);
            redoStack.Clear();
            UpdateUndoRedoButtons();

            if (undoStack.Count > MAX_STEPS)
            {
                var tempStack = new Stack<List<DrawingShape>>(undoStack.Take(MAX_STEPS));
                undoStack.Clear();
                while (tempStack.Count > 0)
                {
                    undoStack.Push(tempStack.Pop());
                }
            }
        }

        private void Undo()
        {
            if (undoStack.Count > 1)
            {
                var currentState = undoStack.Pop();
                redoStack.Push(currentState);
                var previousState = undoStack.Peek();
                shapes = previousState.Select(shape => shape.Clone()).ToList();
                DeselectShape();
                canvas.Invalidate();
            }
        }
        private void Redo()
        {
            if (redoStack.Count > 0)
            {
                var currentState = redoStack.Pop();
                shapes = currentState.Select(shape => shape.Clone()).ToList();
                undoStack.Push(currentState);
                DeselectShape();
                canvas.Invalidate();
                UpdateUndoRedoButtons();
            }
        }
        private void UpdateUndoRedoButtons()
        {
            btnUndo.Enabled = undoStack.Count > 1;
            btnRedo.Enabled = redoStack.Count > 0;
            btnUndo.BackColor = btnUndo.Enabled ? SystemColors.Control : Color.LightGray;
            btnRedo.BackColor = btnRedo.Enabled ? SystemColors.Control : Color.LightGray;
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

        // Класс для прямоугольника
        public class RectangleShape : DrawingShape
        {
            public RectangleF Bounds { get; set; }

            public RectangleShape(Point startPoint, Color fillColor, Color strokeColor, float opacity)
            {
                Bounds = new RectangleF(startPoint.X, startPoint.Y, 0, 0);
                FillColor = fillColor;
                StrokeColor = strokeColor;
                Opacity = opacity;
            }

            public RectangleShape(RectangleF bounds, Color fillColor, Color strokeColor, float opacity)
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
                        g.FillRectangle(brush, Bounds);
                    }
                    g.DrawRectangle(pen, Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
                }
            }

            public override void DrawSelection(Graphics g)
            {
                using (var selectionPen = new Pen(Color.Red, 2f) { DashStyle = DashStyle.Dash })
                {
                    g.DrawRectangle(selectionPen, Bounds.X - 2, Bounds.Y - 2, Bounds.Width + 4, Bounds.Height + 4);
                }
            }

            public override bool Contains(Point point)
            {
                return Bounds.Contains(point);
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
                return new RectangleShape(Bounds, FillColor, StrokeColor, Opacity);
            }

            public override void SaveToXml(XmlWriter writer)
            {
                writer.WriteStartElement("Shape");
                writer.WriteAttributeString("Type", "Rectangle");
                writer.WriteAttributeString("X", Bounds.X.ToString("F2"));
                writer.WriteAttributeString("Y", Bounds.Y.ToString("F2"));
                writer.WriteAttributeString("Width", Bounds.Width.ToString("F2"));
                writer.WriteAttributeString("Height", Bounds.Height.ToString("F2"));
                writer.WriteAttributeString("FillColor", FillColor.Name);
                writer.WriteAttributeString("StrokeColor", StrokeColor.Name);
                writer.WriteAttributeString("Opacity", Opacity.ToString("F2"));
                writer.WriteEndElement();
            }

            public static RectangleShape FromXml(XmlNode node)
            {
                var x = GetFloatAttribute(node, "X");
                var y = GetFloatAttribute(node, "Y");
                var width = GetFloatAttribute(node, "Width");
                var height = GetFloatAttribute(node, "Height");

                var bounds = new RectangleF(x, y, width, height);
                return new RectangleShape(bounds, Color.Black, Color.Black, 1.0f);
            }

            private static float GetFloatAttribute(XmlNode node, string attributeName, float defaultValue = 0)
            {
                var value = node.Attributes?[attributeName]?.Value;
                return float.TryParse(value, out float result) ? result : defaultValue;
            }
        }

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