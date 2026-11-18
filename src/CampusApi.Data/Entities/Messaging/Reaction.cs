using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.Messaging;

public class Reaction
{
    public MessageReactionType Id { get; set; }
    public required string Name { get; set; }
}
