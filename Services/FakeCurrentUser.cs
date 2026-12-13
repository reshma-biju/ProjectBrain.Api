namespace ProjectBrain.Api.Services
{
    public class FakeCurrentUser : ICurrentUser
    {
        public Guid UserId =>
            Guid.Parse("11111111-1111-1111-1111-111111111111");
    }
}
