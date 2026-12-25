using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Infrastructure.Data.Config;

public class TaxProfileConfiguration : IEntityTypeConfiguration<TaxProfile>
{
  public void Configure(EntityTypeBuilder<TaxProfile> builder)
  {
    // The company has one, so two people who fill it in for the first time can't create two.
    builder.Property(profile => profile.Id).ValueGeneratedNever();
    builder.Property(profile => profile.StandardRate).HasPrecision(5, 2);
    builder.Property(profile => profile.CompanyName).HasMaxLength(TaxProfile.CompanyNameMaxLength);
    builder.Property(profile => profile.RegistrationNumber).HasMaxLength(TaxProfile.CodeMaxLength);
    builder.Property(profile => profile.BranchId).HasMaxLength(TaxProfile.CodeMaxLength);
    builder.Property(profile => profile.ActivityCode).HasMaxLength(TaxProfile.CodeMaxLength);
    builder.Property(profile => profile.BookItemCode).HasMaxLength(ItemCode.MaxLength);
    builder.Property(profile => profile.ShippingItemCode).HasMaxLength(ItemCode.MaxLength);
    builder.OwnsOne(profile => profile.Address, address => address.HasPostalAddressColumns());
    builder.Navigation(profile => profile.Address).IsRequired();
  }
}

public class ElectronicInvoiceConfiguration : IEntityTypeConfiguration<ElectronicInvoice>
{
  public void Configure(EntityTypeBuilder<ElectronicInvoice> builder)
  {
    builder.HasElectronicDocumentColumns<ElectronicInvoice, ElectronicInvoiceId>();
    builder.HasIndex(document => new { document.InvoiceId, document.IsProduction }).IsUnique();
    builder.HasOne<Invoice>().WithMany().HasForeignKey(document => document.InvoiceId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

public class ElectronicCreditNoteConfiguration : IEntityTypeConfiguration<ElectronicCreditNote>
{
  public void Configure(EntityTypeBuilder<ElectronicCreditNote> builder)
  {
    builder.HasElectronicDocumentColumns<ElectronicCreditNote, ElectronicCreditNoteId>();
    builder.HasIndex(document => new { document.ReturnId, document.IsProduction }).IsUnique();
    builder.HasOne<CustomerReturn>().WithMany().HasForeignKey(document => document.ReturnId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<Invoice>().WithMany().HasForeignKey(document => document.InvoiceId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

public class ElectronicReceiptConfiguration : IEntityTypeConfiguration<ElectronicReceipt>
{
  public void Configure(EntityTypeBuilder<ElectronicReceipt> builder)
  {
    builder.HasElectronicDocumentColumns<ElectronicReceipt, ElectronicReceiptId>();
    builder.Property(receipt => receipt.Number).HasMaxLength(ElectronicReceipt.NumberMaxLength);
    builder.Property(receipt => receipt.DeviceSerialNumber).HasMaxLength(ElectronicReceipt.DeviceMaxLength);
    builder.Property(receipt => receipt.PreviousReceiptUuid).HasMaxLength(ElectronicDocument.ReferenceMaxLength);
    builder.Property(receipt => receipt.ReceiptUuid).HasMaxLength(ElectronicDocument.ReferenceMaxLength);
    builder.Property(receipt => receipt.PublicUrl).HasMaxLength(ElectronicReceipt.UrlMaxLength);
    builder.HasIndex(receipt => new { receipt.Number, receipt.IsProduction }).IsUnique();

    // Two receipts must not take the same place in the chain of a point of sale.
    builder.HasIndex(receipt => new { receipt.DeviceSerialNumber, receipt.IsProduction, receipt.Sequence }).IsUnique();
    builder.HasOne<Invoice>().WithMany().HasForeignKey(receipt => receipt.InvoiceId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<CustomerReturn>().WithMany().HasForeignKey(receipt => receipt.ReturnId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

internal static class ElectronicDocumentConfiguration
{
  public static void HasElectronicDocumentColumns<TDocument, TId>(this EntityTypeBuilder<TDocument> builder)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId>
  {
    builder.Property(document => document.Id).ValueGeneratedOnAdd();
    builder.Property(document => document.Uuid).HasMaxLength(ElectronicDocument.ReferenceMaxLength);
    builder.Property(document => document.LongId).HasMaxLength(ElectronicDocument.ReferenceMaxLength);
    builder.Property(document => document.SubmissionId).HasMaxLength(ElectronicDocument.ReferenceMaxLength);
    builder.Property(document => document.Error).HasMaxLength(ElectronicDocument.ErrorMaxLength);
    builder.Property(document => document.CancelReason).HasMaxLength(ElectronicDocument.ReasonMaxLength);
    builder.Property(document => document.Version).IsConcurrencyToken();
    builder.HasIndex(document => document.Status);
  }
}

internal static class PostalAddressConfiguration
{
  public static void HasPostalAddressColumns<TOwner>(this OwnedNavigationBuilder<TOwner, PostalAddress> address)
    where TOwner : class
  {
    address.Property(a => a.Governorate).HasMaxLength(PostalAddress.PartMaxLength);
    address.Property(a => a.City).HasMaxLength(PostalAddress.PartMaxLength);
    address.Property(a => a.Street).HasMaxLength(PostalAddress.PartMaxLength);
    address.Property(a => a.BuildingNumber).HasMaxLength(PostalAddress.PartMaxLength);
  }
}
