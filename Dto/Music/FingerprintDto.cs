namespace Dto.Music;

/// <summary>Représentation d'une empreinte avec référence au morceau (réponses API, lecture).</summary>
public class FingerprintDto
{
    public long Token { get; set; }
    public int AnchorTime { get; set; }
    public int MusicId { get; set; }
}
