using Entities;
using Shared;
using Services;
using StubEntities;
using Dto;
using Dto.Query;
using Mappings;
using Microsoft.EntityFrameworkCore;
using Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAutoMapper(
    cfg =>{
        cfg.LicenseKey=builder.Configuration.GetConnectionString("AutoMapperLicenseKey");
    },
    typeof(MusicProfile),
    typeof(AlbumProfile),
    typeof(ArtistProfile)
    );
builder.Services.AddDbContext<AppDB>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IMusicRepository<MusicEntity>, StubMusicRepository>();
builder.Services.AddScoped<IMusicRepository<MusicDto>, MusicService>();
builder.Services.AddScoped<IFingerprintsRepository<FingerprintEntity>, StubFingerprintRepository>();
builder.Services.AddScoped<IMatcher<MatchQueryDto>, MatchingService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); 
}

app.UseHttpsRedirection();

app.MapControllers();
app.Run();