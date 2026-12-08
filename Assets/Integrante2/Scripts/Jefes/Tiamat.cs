using UnityEngine;

// Jefe 1: Tiamat, dragona marina (GDD 8.1). Nivel 1, Mesopotamia, 2.5D.
//   Fase 1: chorros de agua en linea; antes del coletazo levanta la cola (anuncio largo).
//   Fase 2 (desde la mitad de la vida): esferas de agua en abanico desde 4 puntos fijos
//           del borde, ademas de los ataques de la fase 1.
//   Castigo: despues de cada chorro apoya la cabeza en el borde 2 s (ventana del chorro).
//   Recompensa: chip Embestida (la entrega el Integrante 1 al escuchar OnBossDefeated).
//
// Si "fases" esta vacio al empezar, se configura sola con los valores del GDD.
// En el prefab ya viene configurada: los valores se ajustan en el Inspector.
public class Tiamat : JefeBase
{
    [Header("Tiamat")]
    [Tooltip("Puntos fijos del borde desde donde lanza las esferas de la fase 2.")]
    public Transform[] puntosBorde;
    [Tooltip("Bola de agua del chorro y de las esferas (Prefabs/Proyectil_Agua). Vacio = esfera de prueba.")]
    public ProyectilJefe proyectilAgua;
    [Tooltip("Ola de agua del coletazo (Prefabs/Ola_Agua). Vacio = caja de prueba.")]
    public GameObject olaAgua;

    // Posiciones por defecto de los puntos del borde, relativas al jefe (Tiamat emerge a la
    // derecha de la arena y mira hacia la izquierda).
    public static readonly Vector3[] PuntosBordePorDefecto =
    {
        new Vector3(-3f, -1f, 0f), new Vector3(-3f, 2f, 0f), new Vector3(-3f, 5f, 0f), new Vector3(-3f, 8f, 0f)
    };

    protected override void Awake()
    {
        if (fases == null || fases.Length == 0) Configurar();
        base.Awake();
    }

    // Crea los ataques, las fases y los puntos del borde. Reemplaza lo que hubiera.
    public void Configurar()
    {
        nombreJefe = "Tiamat";
        vidaMaxima = 60f;
        pausaAlActivarse = 1.5f;
        tiempoCambioDeFase = 2f;
        colorExpuesto = new Color(0.3f, 0.9f, 1f);

        foreach (AtaqueBase viejo in GetComponents<AtaqueBase>())
        {
            if (Application.isPlaying) Destroy(viejo);
            else DestroyImmediate(viejo);
        }
        CrearPuntosBorde();

        var chorro = gameObject.AddComponent<AtaqueProyectil>();
        chorro.nombre = "Chorro de agua";
        chorro.tiempoAnuncio = 0.8f;
        chorro.colorAnuncio = new Color(0.4f, 0.8f, 1f);
        chorro.ventanaCastigo = 2f;                 // apoya la cabeza en el borde
        chorro.velocidad = 14f;
        chorro.tamano = 0.6f;
        chorro.colorPrueba = new Color(0.2f, 0.6f, 1f);
        chorro.proyectilesPorRafaga = 1;
        chorro.rafagas = 3;
        chorro.tiempoEntreRafagas = 0.3f;
        chorro.apuntarAlJugador = true;
        chorro.prefab = proyectilAgua;

        var coletazo = gameObject.AddComponent<AtaqueBarrido>();
        coletazo.nombre = "Coletazo";
        coletazo.tiempoAnuncio = 1.2f;              // levanta la cola
        coletazo.colorAnuncio = new Color(1f, 0.85f, 0.2f);
        coletazo.ventanaCastigo = 0.5f;
        coletazo.alcance = 35f;
        coletazo.velocidad = 16f;
        coletazo.alto = 2f;
        coletazo.prefabOla = olaAgua;

        var esferas = gameObject.AddComponent<AtaqueProyectil>();
        esferas.nombre = "Esferas de agua";
        esferas.tiempoAnuncio = 1f;
        esferas.colorAnuncio = new Color(0.4f, 0.8f, 1f);
        esferas.ventanaCastigo = 1f;
        esferas.puntosDeDisparo = puntosBorde;
        esferas.velocidad = 8f;
        esferas.tamano = 0.8f;
        esferas.colorPrueba = new Color(0.3f, 0.75f, 1f);
        esferas.proyectilesPorRafaga = 3;
        esferas.anguloAbanico = 40f;
        esferas.rafagas = 2;
        esferas.tiempoEntreRafagas = 0.6f;
        esferas.apuntarAlJugador = true;
        esferas.prefab = proyectilAgua;

        fases = new[]
        {
            new FaseJefe { nombre = "Fase 1: chorros y coletazo", empiezaConVida = 1f,
                           ataques = new AtaqueBase[] { chorro, coletazo }, pausaEntreAtaques = 1.2f },
            new FaseJefe { nombre = "Fase 2: esferas desde el borde", empiezaConVida = 0.5f,
                           ataques = new AtaqueBase[] { esferas, chorro, coletazo }, pausaEntreAtaques = 0.8f },
        };
    }

    void CrearPuntosBorde()
    {
        if (puntosBorde != null)
            foreach (Transform t in puntosBorde)
                if (t != null)
                {
                    if (Application.isPlaying) Destroy(t.gameObject);
                    else DestroyImmediate(t.gameObject);
                }

        puntosBorde = new Transform[PuntosBordePorDefecto.Length];
        for (int i = 0; i < puntosBorde.Length; i++)
        {
            var punto = new GameObject("PuntoBorde_" + (i + 1)).transform;
            punto.SetParent(transform, true);
            punto.position = transform.position + PuntosBordePorDefecto[i];   // en metros del mundo
            puntosBorde[i] = punto;
        }
    }
}
