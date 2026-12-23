namespace Pofi.World
{
    /// <summary>
    /// Adalı modelinin yüzü ve bedeni (23 Aralık 2026): hikâye filmi (<see cref="FilmActor"/>) ile karakterin kendi iskeleti
    /// (ResidentRig) arasındaki tek bağ. Modelde yoksa film ifadesiz oynar.
    /// </summary>
    public interface IMood
    {
        /// <summary>normal, sevinc, saskin, uzgun, korku, kararli, uykulu (tanınmayan ad = normal).</summary>
        void Mood(string ad);
        /// <summary>Cümlesi okunuyor: ağız ve baş oynar.</summary>
        bool Talking { get; set; }
        /// <summary>0 yerde … 1 uçuyor (kanatlı adalıda kanat çırpma).</summary>
        float Fly { get; set; }
    }
}
