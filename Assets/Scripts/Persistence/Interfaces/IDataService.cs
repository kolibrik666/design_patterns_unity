using System.Collections.Generic;

namespace Persistence
{
    public interface IDataService {
        void Save(GameStateData stateData, bool overwrite = true);
        GameStateData Load(string name);
        void Delete(string name);
        void DeleteAll();
        IEnumerable<string> ListSaves();
    }
}