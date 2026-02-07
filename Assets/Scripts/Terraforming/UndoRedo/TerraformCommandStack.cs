using System;
using System.Collections.Generic;

namespace MarchingCubes.Terraforming
{
    public class TerraformCommandStack
    {
        private readonly Stack<ITerraformCommand> _undoStack;
        private readonly Stack<ITerraformCommand> _redoStack;
        private readonly int _maxDepth;

        public event Action OnStackChanged;

        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;
        public int UndoCount => _undoStack.Count;
        public int RedoCount => _redoStack.Count;

        public TerraformCommandStack(int maxDepth = 50)
        {
            _maxDepth = maxDepth;
            _undoStack = new Stack<ITerraformCommand>(_maxDepth);
            _redoStack = new Stack<ITerraformCommand>(_maxDepth);
        }

        public void Execute(ITerraformCommand command)
        {
            if (command == null) return;

            command.Execute();
            _undoStack.Push(command);
            _redoStack.Clear();

            TrimStack();
            OnStackChanged?.Invoke();
        }

        public void Undo()
        {
            if (!CanUndo) return;

            var command = _undoStack.Pop();
            command.Undo();
            _redoStack.Push(command);

            OnStackChanged?.Invoke();
        }

        public void Redo()
        {
            if (!CanRedo) return;

            var command = _redoStack.Pop();
            command.Execute();
            _undoStack.Push(command);

            OnStackChanged?.Invoke();
        }

        public void Clear()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            OnStackChanged?.Invoke();
        }

        private void TrimStack()
        {
            while (_undoStack.Count > _maxDepth)
            {
                var items = _undoStack.ToArray();
                _undoStack.Clear();
                for (int i = items.Length - _maxDepth; i < items.Length; i++)
                {
                    _undoStack.Push(items[i]);
                }
            }
        }

        public string GetUndoDescription()
        {
            return CanUndo ? _undoStack.Peek().Description : null;
        }

        public string GetRedoDescription()
        {
            return CanRedo ? _redoStack.Peek().Description : null;
        }
    }
}
