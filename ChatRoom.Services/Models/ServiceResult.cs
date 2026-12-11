namespace ChatRoom.Services.Models
{
    public sealed class ServiceResult<T>
    {
        public OperationResult Status { get; init; }

        public T Data { get; init; }

        public bool Succeeded => this.Status == OperationResult.Success;

        public static ServiceResult<T> Success(T data)
            => new() { Status = OperationResult.Success, Data = data };

        public static ServiceResult<T> Failure(OperationResult status)
            => new() { Status = status };
    }
}
