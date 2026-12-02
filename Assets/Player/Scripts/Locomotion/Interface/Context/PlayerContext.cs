using System;

namespace Player.Interfaces.Movement.Context
{
    /// <summary>
    /// Provides the active controller's interfaces to legacy movement systems.
    /// This registry deliberately supports one active player controller.
    /// </summary>
    public static class PlayerContext
    {
        private static object _owner;

        public static IMovementContext Movement { get; private set; }
        public static IDataProvider State { get; private set; }
        public static IOrientationDataProvider Orientation { get; private set; }

        public static bool TryRegister(
            object owner,
            IMovementContext movement,
            IDataProvider state,
            IOrientationDataProvider orientation)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            if (_owner != null && !ReferenceEquals(_owner, owner))
                return false;

            _owner = owner;
            Movement = movement;
            State = state;
            Orientation = orientation;
            return true;
        }

        public static void Unregister(object owner)
        {
            if (owner == null || !ReferenceEquals(_owner, owner))
                return;

            Movement = null;
            State = null;
            Orientation = null;
            _owner = null;
        }
    }
}
