using UnityEngine;

// Tiempo fijo para las pruebas en juego (Enter Play Mode).
// Con la ventana de Unity sin foco el editor da pocos cuadros por segundo: cada cuadro avanzaba hasta 0,33 s
// de juego, las flechas y los barridos "atravesaban" al jugador sin tocarlo y las esperas cortas se pasaban
// en uno o dos cuadros (docs/PENDIENTES.md, "Tests que dependen del tiempo real").
// Con Time.captureDeltaTime cada cuadro avanza siempre Paso segundos de juego, vaya rapido o lento el editor:
// la prueba hace lo mismo con o sin foco (solo tarda mas en tiempo real si el editor va lento).
// Uso: Fijar() justo despues de EnterPlayMode y Soltar() antes de ExitPlayMode. Las esperas, con Time.time.
public static class TiempoDePrueba
{
    public const float Paso = 1f / 60f;

    public static void Fijar() => Time.captureDeltaTime = Paso;
    public static void Soltar() => Time.captureDeltaTime = 0f;
}
