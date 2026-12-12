using System;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// The current virtual desktop: its id, its 1-based position, and its name.
    /// </summary>
    internal sealed class DesktopInfo : IEquatable<DesktopInfo>
    {
        public DesktopInfo(Guid id, int number, int count, string? customName)
        {
            Id = id;
            Number = number;
            Count = count;
            HasCustomName = !string.IsNullOrWhiteSpace(customName);
            Name = HasCustomName ? customName!.Trim() : "Desktop " + number;
        }

        public Guid Id { get; }

        public int Number { get; }

        public int Count { get; }

        public bool HasCustomName { get; }

        /// <summary>The name the user gave it, or "Desktop N" as Windows shows it.</summary>
        public string Name { get; }

        /// <summary>"3 - Workstation" (with a middle dot) for a named desktop, "Desktop 5" otherwise.</summary>
        public string Caption
        {
            get { return HasCustomName ? Number + " · " + Name : Name; }
        }

        public bool Equals(DesktopInfo? other)
        {
            return other != null
                && Id == other.Id
                && Number == other.Number
                && Count == other.Count
                && Name == other.Name;
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as DesktopInfo);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Id, Number, Count, Name);
        }
    }
}
