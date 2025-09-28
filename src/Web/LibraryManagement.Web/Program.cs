using LibraryManagement.Web.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/web-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddRazorPages();

// HTTP Clients for microservices
builder.Services.AddHttpClient<IBookApiService, BookApiService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiServices:BookService"] ?? "http://localhost:5001");
});

builder.Services.AddHttpClient<IUserApiService, UserApiService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiServices:UserService"] ?? "http://localhost:5002");
});

builder.Services.AddHttpClient<ILoanApiService, LoanApiService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiServices:LoanService"] ?? "http://localhost:5003");
});

// Session support
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapRazorPages();

app.Run();
