using Persistence;

namespace Commands {
    public class LoadGameCommand : ICommand {
        private readonly string _gameName;

        public bool IsUndoable => false;

        public LoadGameCommand(string gameName) {
            _gameName = gameName;
        }

        public void Execute() {
            PersistenceManager.Instance.LoadGame(_gameName);
        }

        public void Undo() {
            // Load game operation cannot be undone
        }
    }
}