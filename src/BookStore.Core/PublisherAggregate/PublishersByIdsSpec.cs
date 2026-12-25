namespace BookStore.Core.PublisherAggregate;

public class PublishersByIdsSpec : Specification<Publisher>
{
  public PublishersByIdsSpec(IEnumerable<PublisherId> publisherIds)
  {
    var ids = publisherIds.Distinct().ToList();
    Query.Where(publisher => ids.Contains(publisher.Id));
  }
}
