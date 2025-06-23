using System;
namespace RoomCreateScripts
{
    public class UIItemClickedEvent
    {
        public InteractableObject WorldObject { get; }
        public UIItemClickedEvent(InteractableObject obj) => WorldObject = obj;
    }

    public class WorldObjectClickedEvent
    {
        public InteractableObject WorldObject { get; }
        public WorldObjectClickedEvent(InteractableObject obj) => WorldObject = obj;
    }

    public static class UIEventBus
    {
        public static event Action<UIItemClickedEvent> OnItemClicked;
        public static void Publish(UIItemClickedEvent evt) => OnItemClicked?.Invoke(evt);
    }

    public static class WorldEventBus
    {
        public static event Action<WorldObjectClickedEvent> OnObjectClicked;
        public static void Publish(WorldObjectClickedEvent evt) => OnObjectClicked?.Invoke(evt);
    }
}