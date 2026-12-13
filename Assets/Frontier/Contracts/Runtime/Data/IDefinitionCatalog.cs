using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Looks up content definitions by id. Registered as a service in Bootstrap
    /// (<c>Services.Get&lt;IDefinitionCatalog&gt;()</c>); tests build a <see cref="DefinitionCatalog"/> directly.
    /// </summary>
    public interface IDefinitionCatalog
    {
        /// <summary>Finds a definition of type <typeparamref name="T"/> (or a subclass) with this id.</summary>
        bool TryGet<T>(string id, out T definition) where T : Definition;

        /// <summary>Like <see cref="TryGet{T}"/> but throws <see cref="KeyNotFoundException"/> when missing.</summary>
        T Get<T>(string id) where T : Definition;

        bool Contains(string id);

        /// <summary>Every definition assignable to <typeparamref name="T"/>, in id order.</summary>
        IEnumerable<T> All<T>() where T : Definition;

        int Count { get; }
    }
}
