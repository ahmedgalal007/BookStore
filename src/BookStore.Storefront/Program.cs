using System.Text.Encodings.Web;
using System.Text.Unicode;
using BookStore.Storefront;
using BookStore.Storefront.Api;
using BookStore.Storefront.Auth;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddBookStoreLocalization();

// "web" is the API's name in the Aspire host, resolved by service discovery.
builder.Services.AddHttpClient<ShopApi>(client => client.BaseAddress = new Uri("https+http://web"));
builder.Services.AddHttpClient<CoverApi>(client => client.BaseAddress = new Uri("https+http://web"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<Cart>();
builder.Services.AddScoped<CurrencyChoice>();
builder.Services.AddScoped(StructuredData.Create);

// Sends Arabic letters as they are, not as codes six times as long.
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddCustomerSignIn();
builder.Services.AddAuthorization();

builder.Services.AddRazorPages()
    .AddMvcOptions(options => options.Filters.Add<ApiFailureFilter>())
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error", "?status={0}");
app.UseHttpsRedirection();

app.UseRequestLocalization();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapCultureSwitch();
CurrencyChoice.MapSwitch(app);
app.MapCovers();
app.MapDefaultEndpoints();

app.Run();
