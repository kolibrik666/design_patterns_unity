namespace Persistence
{
    /// <summary>
    /// Interface for objects that need to update their save data before saving
    /// </summary>
    public interface IPreSave : ISaveable
    {
        /// <summary>
        /// Called before saving to update the current state to save data
        /// </summary>
        void PreSaveData();
    }
}