using System;
using UnityEngine;
namespace Petble.Activities
{
    [Serializable] public sealed class ActivityDefinition
    {
        public string id;
        public bool mandatory=true,implemented;
    }
    [CreateAssetMenu(menuName="Petble/Activity catalog")]
    public sealed class ActivityCatalog : ScriptableObject
    {
        public ActivityDefinition[] activities={
            new ActivityDefinition{id="rest",implemented=true},new ActivityDefinition{id="play"},
            new ActivityDefinition{id="affection"},new ActivityDefinition{id="give-paw"},new ActivityDefinition{id="music"}};
    }
}
