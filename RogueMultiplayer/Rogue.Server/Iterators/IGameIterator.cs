namespace Rogue.Server.Iterators;

public interface IGameIterator<T>
{
    bool HasNext();
    T Next();
}
