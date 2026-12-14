using System;
using System.Text.Json.Serialization;

namespace FastPekar.Core.Entities
{

    public class ToDoItem
    {
        public Guid Id { get; }
        public ToDoUser User { get; }
        public string Name { get; }
        public DateTime CreatedAt { get; }
        public ToDoItemState State { get; set; }
        public DateTime? StateChangedAt { get; set; }
        public DateTime Deadline { get; }

        public ToDoItem(ToDoUser user, string name, DateTime deadline)
        {
            Id = Guid.NewGuid();
            User = user;
            Name = name;
            CreatedAt = DateTime.UtcNow;
            State = ToDoItemState.Active;
            StateChangedAt = null;
            Deadline = deadline;
        }

        [JsonConstructor]
        public ToDoItem(Guid id, ToDoUser user, string name, DateTime createdAt,
                ToDoItemState state, DateTime? stateChangedAt, DateTime deadline)
        {
            Id = id;
            User = user;
            Name = name;
            CreatedAt = createdAt;
            State = state;
            StateChangedAt = stateChangedAt;
            Deadline = deadline;
        }
    }
}