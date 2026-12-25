using BookStore.Core.ContributorAggregate;

namespace BookStore.UseCases.Contributors;
public record ContributorDto(ContributorId Id, ContributorName Name, PhoneNumber PhoneNumber);
