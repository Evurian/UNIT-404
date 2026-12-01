using System.Collections.Generic;

// Valores de la seccion 6 del GDD. Los numeros se guardan en PlayerPrefs: no cambiar los existentes.
public enum ChipId
{
    Ninguno       = 0,
    Pulso         = 1,
    Reparacion    = 2,
    Embestida     = 3,
    EsquivaFase   = 4,
    RalentiCronal = 5,
    Cronoespada   = 6,
    OndaEco       = 7,
    EscudoEspejo  = 8,
    Llamarada     = 9,
    // Chips de apoyo (6.2)
    PulsoTriple   = 20,
    Iman          = 21,
    Vision        = 22,
    Bateria       = 23,
}

public readonly struct ChipInfo
{
    public readonly ChipId id;
    public readonly string nombre;
    public readonly int costo;       // unidades de combustible por uso
    public readonly float recarga;   // segundos
    public readonly string efecto;

    public ChipInfo(ChipId id, string nombre, int costo, float recarga, string efecto)
    {
        this.id = id; this.nombre = nombre; this.costo = costo; this.recarga = recarga; this.efecto = efecto;
    }
}

public static class ChipCatalog
{
    static readonly Dictionary<ChipId, ChipInfo> infos = new Dictionary<ChipId, ChipInfo>
    {
        { ChipId.Pulso,         new ChipInfo(ChipId.Pulso,         "Pulso",           0, 0.5f, "Disparo recto; apunta al objetivo fijado") },
        { ChipId.Reparacion,    new ChipInfo(ChipId.Reparacion,    "Reparacion",      2, 15f,  "Recupera 1 vida") },
        { ChipId.Embestida,     new ChipInfo(ChipId.Embestida,     "Embestida",       1, 4f,   "Impulso que dana al enemigo que toca") },
        { ChipId.EsquivaFase,   new ChipInfo(ChipId.EsquivaFase,   "Esquiva de fase", 1, 3f,   "Desplazamiento corto, 0.4 s sin dano") },
        { ChipId.RalentiCronal, new ChipInfo(ChipId.RalentiCronal, "Ralenti cronal",  3, 20f,  "Ralentiza el tiempo 3 s alrededor") },
        { ChipId.Cronoespada,   new ChipInfo(ChipId.Cronoespada,   "Cronoespada",     0, 1.5f, "Corte en arco de dano alto") },
        { ChipId.OndaEco,       new ChipInfo(ChipId.OndaEco,       "Onda de eco",     2, 12f,  "Aturde 2 s, revela y cancela rituales") },
        { ChipId.EscudoEspejo,  new ChipInfo(ChipId.EscudoEspejo,  "Escudo espejo",   1, 8f,   "Refleja proyectiles durante 1 s") },
        { ChipId.Llamarada,     new ChipInfo(ChipId.Llamarada,     "Llamarada",       2, 6f,   "Cono de fuego con dano continuo") },
        { ChipId.PulsoTriple,   new ChipInfo(ChipId.PulsoTriple,   "Pulso triple",    1, 0.8f, "3 pulsos en abanico") },
        { ChipId.Iman,          new ChipInfo(ChipId.Iman,          "Iman",            1, 10f,  "Atrae fragmentos y glifos 5 s") },
        { ChipId.Vision,        new ChipInfo(ChipId.Vision,        "Vision",          1, 12f,  "Muestra los campos de vision 8 s") },
        { ChipId.Bateria,       new ChipInfo(ChipId.Bateria,       "Bateria",         0, 1f,   "+3 combustible; 1 uso por punto de control") },
    };

    public static bool Exists(ChipId id) => infos.ContainsKey(id);

    public static ChipInfo Get(ChipId id) =>
        infos.TryGetValue(id, out var info) ? info : new ChipInfo(ChipId.Ninguno, "", 0, 0f, "");

    // Chip que suelta el guardian de cada nivel (6.1).
    public static ChipId BossReward(int level)
    {
        switch (level)
        {
            case 1: return ChipId.Embestida;
            case 2: return ChipId.EsquivaFase;
            case 3: return ChipId.RalentiCronal;
            case 4: return ChipId.Cronoespada;
            case 5: return ChipId.OndaEco;
            case 6: return ChipId.EscudoEspejo;
            case 7: return ChipId.Llamarada;
            default: return ChipId.Ninguno;
        }
    }
}
