using GraphicRedaktor.Figures;
using System.Collections.Generic;
using System.Linq;

namespace GraphicRedaktor.Services
{
    public class UndoRedoService
    {
        private Stack<List<DrawingShape>> undoStack = new Stack<List<DrawingShape>>();
        private Stack<List<DrawingShape>> redoStack = new Stack<List<DrawingShape>>();
        private const int MAX_STEPS = 6;

        public bool CanUndo => undoStack.Count > 1;
        public bool CanRedo => redoStack.Count > 0;

        public void SaveState(List<DrawingShape> shapes)
        {
            var stateCopy = shapes.Select(shape => shape.Clone()).ToList();
            undoStack.Push(stateCopy);
            redoStack.Clear();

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

        public List<DrawingShape> Undo()
        {
            if (CanUndo)
            {
                var currentState = undoStack.Pop();
                redoStack.Push(currentState);
                return undoStack.Peek().Select(shape => shape.Clone()).ToList();
            }
            return null;
        }

        public List<DrawingShape> Redo()
        {
            if (CanRedo)
            {
                var state = redoStack.Pop();
                undoStack.Push(state.Select(shape => shape.Clone()).ToList());
                return state.Select(shape => shape.Clone()).ToList();
            }
            return null;
        }

        public void Clear()
        {
            undoStack.Clear();
            redoStack.Clear();
        }

        // Новые методы для упрощения работы из MainForm
        public void PerformUndo(ref List<DrawingShape> shapes)
        {
            var newState = Undo();
            if (newState != null)
            {
                shapes = newState;
            }
        }

        public void PerformRedo(ref List<DrawingShape> shapes)
        {
            var newState = Redo();
            if (newState != null)
            {
                shapes = newState;
            }
        }

        public void SaveCurrentState(ref List<DrawingShape> shapes)
        {
            SaveState(shapes);
        }
    }
}