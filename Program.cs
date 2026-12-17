using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PetVet.Data;
using PetVet.Models;
using PetVet.Services;
var builder=WebApplication.CreateBuilder(args);
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath,"App_Data"));
var culture=new CultureInfo("tr-TR"); CultureInfo.DefaultThreadCurrentCulture=culture; CultureInfo.DefaultThreadCurrentUICulture=culture;
builder.Services.AddControllersWithViews(o=>{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((v,f)=>$"{f} için geçerli bir değer girin.");
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(f=>$"{f} sayısal olmalıdır.");
    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_=>"Bu alan zorunludur.");
});
builder.Services.AddDbContext<PetVetDb>(o=>o.UseSqlite(builder.Configuration.GetConnectionString("Default"))
    // İlk migration elle yazılmış SQL içerir; model snapshot dotnet ef ile oluşturulabilir.
    .ConfigureWarnings(w=>w.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddIdentity<Kullanici,IdentityRole>(o=>{
    o.Password.RequiredLength=8; o.Password.RequireDigit=true; o.Password.RequireUppercase=false; o.Password.RequireLowercase=false; o.Password.RequireNonAlphanumeric=false;
    o.Stores.SchemaVersion=IdentitySchemaVersions.Version1; o.User.RequireUniqueEmail=true; o.Lockout.MaxFailedAccessAttempts=5; o.Lockout.DefaultLockoutTimeSpan=TimeSpan.FromMinutes(5);
}).AddEntityFrameworkStores<PetVetDb>().AddDefaultTokenProviders();
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath,"App_Data","keys")));
builder.Services.AddSingleton<SqliteTicketStore>();
builder.Services.ConfigureApplicationCookie(o=>{
    o.Cookie.Name="PetVet.Oturum"; o.Cookie.HttpOnly=true; o.Cookie.SameSite=SameSiteMode.Lax; o.Cookie.SecurePolicy=CookieSecurePolicy.SameAsRequest;
    o.LoginPath="/hesap/giris"; o.AccessDeniedPath="/hesap/yetkisiz"; o.ExpireTimeSpan=TimeSpan.FromHours(2); o.SlidingExpiration=true;
    o.Events.OnRedirectToLogin=c=>{ if(c.Request.Path.StartsWithSegments("/api")||c.Request.Path.StartsWithSegments("/mcp")) { c.Response.StatusCode=401;return Task.CompletedTask; }
        var path=c.Request.Path.StartsWithSegments("/hekim")?"/hekim/giris":c.Request.Path.StartsWithSegments("/admin")?"/admin/giris":"/hesap/giris"; c.Response.Redirect(path+"?returnUrl="+Uri.EscapeDataString(c.Request.Path.ToString()+c.Request.QueryString));return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied=c=>{if(c.Request.Path.StartsWithSegments("/api")||c.Request.Path.StartsWithSegments("/mcp"))c.Response.StatusCode=403;else c.Response.Redirect("/hesap/yetkisiz");return Task.CompletedTask;};
});
builder.Services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme).Configure<SqliteTicketStore>((o,s)=>o.SessionStore=s);
builder.Services.Configure<SecurityStampValidatorOptions>(o=>o.ValidationInterval=TimeSpan.FromMinutes(5));
builder.Services.AddHttpContextAccessor(); builder.Services.AddScoped<KlinikServisi>();
builder.Services.AddMcpServer().WithHttpTransport(o=>o.Stateless=true).WithToolsFromAssembly();
var app=builder.Build();
using(var scope=app.Services.CreateScope()) await Seed.Baslat(scope.ServiceProvider,app.Configuration);
if(!app.Environment.IsDevelopment()) app.UseExceptionHandler("/home/hata");
app.UseRequestLocalization(new RequestLocalizationOptions().SetDefaultCulture("tr-TR").AddSupportedCultures("tr-TR").AddSupportedUICultures("tr-TR"));
app.UseStaticFiles(); app.UseRouting(); app.UseAuthentication(); app.UseAuthorization();
// Cookie ile yapılan MCP yazma çağrılarında başka bir web kökeninden gelen isteği reddet.
app.Use(async (ctx,next)=>{
    if(ctx.Request.Path.StartsWithSegments("/mcp")&&ctx.Request.Headers.TryGetValue("Origin",out var origin)&&origin.Count>0&&origin.ToString()!=$"{ctx.Request.Scheme}://{ctx.Request.Host}") { ctx.Response.StatusCode=403;return; }
    await next();
});
app.MapMcp("/mcp").RequireAuthorization(new Microsoft.AspNetCore.Authorization.AuthorizeAttribute{Roles="Üye"});
app.MapControllerRoute("default","{controller=Home}/{action=Index}/{id?}");
app.Run();
