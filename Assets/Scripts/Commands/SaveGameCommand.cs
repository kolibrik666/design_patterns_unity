using Persistence;

namespace Commands {
    public class SaveGameCommand : ICommand {
        private readonly string _saveName;
        private readonly bool _overwrite;

        public bool IsUndoable => false;

        public SaveGameCommand(string saveName = null, bool overwrite = true) {
            _saveName = saveName;
            _overwrite = overwrite;
        }

        public void Execute() {
            PersistenceManager.Instance.SaveGame();
        }

        public void Undo() {
            // Save game operation cannot be undone
        }
    }
}