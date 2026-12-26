using BookStore.Admin;
using BookStore.Admin.Api;
using BookStore.Admin.Auth;
using BookStore.Admin.Components;
using MudBlazor;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddBookStoreLocalization();

// "web" is the API's name in the Aspire host, resolved by service discovery.
builder.Services.AddHttpClient<ContributorsClient>(client => client.BaseAddress = new Uri("https+http://web"));
builder.Services.AddHttpClient<AuthApi>(client => client.BaseAddress = new Uri("https+http://web"));
builder.Services.AddHttpClient<StoreApi>(client => client.BaseAddress = new Uri("https+http://web"));
builder.Services.AddHttpClient<CoverApi>(client => client.BaseAddress = new Uri("https+http://web"));

builder.Services.AddStaffSignIn();

builder.Services.AddMudServices(options =>
    options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter);
builder.Services.AddTransient<MudLocalizer, ArabicMudLocalizer>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseAuthentication();
app.UsePasswordChange();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapSignOut();
app.MapCovers();
app.MapCultureSwitch();
app.MapDefaultEndpoints();

app.Run();
