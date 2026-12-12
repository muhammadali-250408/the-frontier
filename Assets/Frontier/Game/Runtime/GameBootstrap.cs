using Frontier.Contracts;
using Frontier.Player;
using UnityEngine;

namespace Frontier.Game
{
    /// <summary>
    /// Composition root for the Phase 0 test scene: the only place modules meet.
    /// Once the service registry and fakes installer land (PR #1), Awake becomes:
    ///   Services.Install(new ServiceRegistry(), new EventBus());
    ///   Frontier.Fakes.FakeServices.InstallAll();
    ///   Services.Register&lt;IPlayer&gt;(player);
    /// Until then it only exposes the scene's player.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;

        /// <summary>The player in this scene, or null if there is none.</summary>
        public IPlayer Player => player;

        void Awake()
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (player == null) Debug.LogWarning("[Frontier.Game] No FirstPersonController in the scene.");
        }
    }
}
