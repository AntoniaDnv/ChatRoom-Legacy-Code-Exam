namespace ChatRoom.Services.Models
{
    /// <summary>
    /// Outcome of a service operation. Controllers translate it into HTTP responses.
    /// </summary>
    public enum OperationResult
    {
        Success,
        RoomNotFound,
        UserNotFound,
        NotOwner,
        NotMember,
        AlreadyMember,
        CannotRemoveOwner,
    }
}
