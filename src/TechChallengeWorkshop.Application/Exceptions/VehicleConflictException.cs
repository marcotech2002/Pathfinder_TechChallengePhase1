namespace TechChallengeWorkshop.Application.Exceptions
{
    public sealed class VehicleConflictException : Exception
    {
        public VehicleConflictException(string message) : base("A vehicle with the same license plate already exists.")
        {
        }
    }
}