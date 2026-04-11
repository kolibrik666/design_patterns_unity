using System.Collections.Generic;
using UnityEngine;

public class CommandManager : Singleton<CommandManager>
{
    private Stack<ICommand> _undoStack = new Stack<ICommand>();

    [SerializeField] private int _maxUndoSteps = 50;

    public void ExecuteCommand(ICommand command)
    {
        command.Execute();
        _undoStack.Push(command);
        
        if (_undoStack.Count > _maxUndoSteps)
        {
            var commands = _undoStack.ToArray();
            _undoStack.Clear();
            for (int i = commands.Length - _maxUndoSteps; i < commands.Length; i++)
            {
                _undoStack.Push(commands[i]);
            }
        }
    }

    public void Undo()
    {
        while (_undoStack.Count > 0)
        {
            ICommand command = _undoStack.Pop();
            
            if (command.IsUndoable)
            {
                command.Undo();
                break;
            }
        }
    }
    
}