using BookStore.Core.ContributorAggregate;

namespace BookStore.UseCases.Contributors.Delete;

public record DeleteContributorCommand(ContributorId ContributorId) : ICommand<Result>;
