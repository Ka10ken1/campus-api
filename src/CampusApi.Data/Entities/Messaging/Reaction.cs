using CampusApi.Data.Enums.Messaging;


namespace CampusApi.Data.Entities.Messaging;

public class Reaction
{
    public MessageReactionTypeEnum Id { get; set; }
    public required string Name { get; set; }
}
