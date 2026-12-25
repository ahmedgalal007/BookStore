using BookStore.Core.ContributorAggregate;

namespace BookStore.UseCases.Contributors.GetById;

public record GetContributorByIdQuery(ContributorId ContributorId) : IQuery<Result<ContributorDto>>;
