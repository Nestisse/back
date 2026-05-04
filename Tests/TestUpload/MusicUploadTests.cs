using Xunit;
using Dto;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Linq;

namespace Tests.TestUpload
{
    public class MusicUploadDtoTests
    {
        [Fact]
        public void Validate_ShouldReturnTrue_WhenModelIsValid()
        {
            var dto = new MusicUploadDto
            {
                Music = new MusicDto
                {
                    Title = "Get Lucky",
                    Album = new AlbumDto { MainArtist = new ArtistDto { Name = "Daft Punk" }, Title = "RAM", Year = 2013 }
                },
                Fingerprints = new List<FingerprintDto>
                {
                    new FingerprintDto { Token = 12345u, AnchorTime = 0 }
                }
            };

            var validationResults = ValidateModel(dto);
            Assert.Empty(validationResults);
        }

        [Fact]
        public void Validate_ShouldReturnError_WhenMusicObjectIsMissing()
        {
            var dto = new MusicUploadDto
            {
                Music = null, // L'objet Music entier est manquant : doit retourner une erreur
                Fingerprints = new List<FingerprintDto> { new FingerprintDto { Token = 1, AnchorTime = 1 } }
            };

            var validationResults = ValidateModel(dto);
            Assert.NotEmpty(validationResults);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Music"));
        }

        [Fact]
        public void Validate_ShouldReturnError_WhenAlbumIsMissing()
        {
            var dto = new MusicUploadDto
            {
                // L'objet Music n'a pas d'album : doit retourner une erreur
                Music = new MusicDto { Title = "Get Lucky", Album = null, FeaturingArtists = new List<ArtistDto>() },
                Fingerprints = new List<FingerprintDto> { new FingerprintDto { Token = 1, AnchorTime = 1 } }
            };

            var validationResults = ValidateModel(dto.Music);
            Assert.NotEmpty(validationResults);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Album"));
        }

        private IList<ValidationResult> ValidateModel(object model)
        {
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(model, null, null);
            Validator.TryValidateObject(model, validationContext, validationResults, true);
            return validationResults;
        }
    }

}
