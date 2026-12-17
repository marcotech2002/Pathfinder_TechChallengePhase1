
namespace TechChallengeWorkshop.Domain.Common
{
    // Base entity
    public abstract class Entity
    {
        public Guid Id { get; protected set; }

        protected Entity()
        {
            Id = Guid.NewGuid();
        }
    }
}
