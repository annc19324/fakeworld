using UnityEngine;
#if FAKEWORLD_NGO
using Unity.Netcode.Components;
#endif

namespace FakeWorld.Networking
{
#if FAKEWORLD_NGO
    /// <summary>
    /// Owner-authoritative NetworkTransform for responsive two-player movement in the Phase 1 multiplayer prototype.
    /// Phase 5 will add full server-side movement validation and reconciliation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnerNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative()
        {
            return false;
        }
    }
#else
    [DisallowMultipleComponent]
    public sealed class OwnerNetworkTransform : MonoBehaviour
    {
    }
#endif
}
