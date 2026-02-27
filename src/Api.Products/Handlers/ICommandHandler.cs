namespace Api.Products.Handlers;

public interface ICommandHandler<in TCommand>
{
    Task Handle(TCommand command,  CancellationToken cancellationToken);
}

public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> Handle(TCommand command,  CancellationToken cancellationToken);
}