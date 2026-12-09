namespace Shared.Common.Domain.Model
{
    public abstract class BaseModel
    {
        public DateTime DateCreated {get; set;}
        public DateTime DateUpdated {get; set;}
        public Guid CreatedBy {get; set;}
        public Guid UpdatedBy {get; set;}
        public bool IsActive {get; set;}
    }
}