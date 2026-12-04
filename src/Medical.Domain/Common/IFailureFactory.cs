namespace Medical.Domain.Common;

/// <summary>Lets generic code (pipeline behaviors) create a failed result of a concrete result type.</summary>
public interface IFailureFactory<TSelf>
    where TSelf : IFailureFactory<TSelf>
{
    static abstract TSelf CreateFailure(Error failure);
}
