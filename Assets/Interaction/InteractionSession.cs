using System;
using UnityEngine;
namespace Petble.Interaction
{
    public static class InteractionSession
    {
        public static int Version {get;private set;}
        public static string Id {get;private set;}=Guid.NewGuid().ToString("N");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() { unchecked {Version++;} Id=Guid.NewGuid().ToString("N"); }
    }
}
