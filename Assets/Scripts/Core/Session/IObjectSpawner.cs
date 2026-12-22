namespace Soroka.Core
{
    /// <summary>Puts objects in the room. The real version is written in a later migration step.</summary>
    public interface IObjectSpawner
    {
        void Spawn(EnvironmentData environment);
        void Remove(string objectId);
        void Clear();
    }
}
