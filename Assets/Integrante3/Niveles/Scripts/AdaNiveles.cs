using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unit404.Integrante3.Jefes;
using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Diálogos de Ada en los niveles 5 a 8 (GDD §6 y §13: "diálogos de Ada en cada nivel"). Los del Integrante 4
    /// (AdaDialogue) solo cubren los niveles 1 a 4 y en los demás dan una frase genérica; este componente, que el
    /// constructor añade junto al LevelNarrator, dice en el panel de Ada del HUD (HudExtrasView.SetAdaMessage):
    /// la misión al empezar, la pista del tramo siguiente al pulsar T en cada punto de control, avisos del jefe
    /// (al aparecer y en cada fase, con su ventana de castigo), su derrota y la frase final. El texto se escribe
    /// letra a letra para que se note que Ada habla. No se toca ningún script del Integrante 4.
    /// </summary>
    public class AdaNiveles : MonoBehaviour
    {
        public int nivel = 5;
        [Tooltip("Letras por segundo al escribir cada frase.")]
        public float letrasPorSegundo = 45f;

        HudExtrasView hud;
        Jefes.JefeBase jefe;
        bool jefeVisto, derrotado, terminado;
        readonly List<AdaCheckpointMessage> puntos = new List<AdaCheckpointMessage>();
        readonly List<bool> abiertos = new List<bool>();
        Coroutine escribiendo;

        /// <summary>Última frase dicha (para las pruebas).</summary>
        public string Ultima { get; private set; }

        void OnEnable()
        {
            GameEvents.OnBossDefeated += JefeDerrotado;
            GameEvents.OnLevelCompleted += Completado;
            GameEvents.OnPlayerRespawned += Reaparece;
        }

        void OnDisable()
        {
            GameEvents.OnBossDefeated -= JefeDerrotado;
            GameEvents.OnLevelCompleted -= Completado;
            GameEvents.OnPlayerRespawned -= Reaparece;
            if (jefe != null) jefe.OnFaseCambiada -= Fase;
        }

        IEnumerator Start()
        {
            hud = FindFirstObjectByType<HudExtrasView>();
            jefe = FindFirstObjectByType<Jefes.JefeBase>();
            if (jefe != null) jefe.OnFaseCambiada += Fase;
            puntos.AddRange(FindObjectsByType<AdaCheckpointMessage>(FindObjectsSortMode.None));
            foreach (var p in puntos) abiertos.Add(false);
            yield return null;                      // después del LevelNarrator, que pone la frase genérica
            Decir(DialogosAda.Inicio(nivel));
        }

        void Update()
        {
            // Pista al cerrar (T) el cartel "Mensaje de Ada" de un punto de control: el LevelNarrator dice la genérica.
            for (int i = 0; i < puntos.Count; i++)
            {
                if (puntos[i] == null || puntos[i].card == null) continue;
                bool abierto = puntos[i].card.activeSelf;
                if (abiertos[i] && !abierto) Decir(DialogosAda.Pista(nivel, puntos[i].index));
                abiertos[i] = abierto;
            }
            if (!jefeVisto && jefe != null && jefe.Activo && !jefe.Derrotado)
            {
                jefeVisto = true;
                Decir(DialogosAda.Jefe(nivel, 1));
            }
        }

        void Fase(int fase)
        {
            if (fase > 1) Decir(DialogosAda.Jefe(nivel, fase));
        }

        void Reaparece()
        {
            jefeVisto = false;                       // el jefe vuelve a la fase 1: Ada lo recuerda al reactivarse
        }

        void JefeDerrotado()
        {
            if (derrotado) return;
            derrotado = true;
            Decir(DialogosAda.Derrota(nivel));
        }

        void Completado()
        {
            if (terminado) return;
            terminado = true;
            Decir(DialogosAda.Fin(nivel));          // después del LevelNarrator (se suscribió antes)
        }

        public void Decir(string linea)
        {
            if (string.IsNullOrEmpty(linea)) return;
            Ultima = linea;
            if (hud == null) hud = FindFirstObjectByType<HudExtrasView>();
            if (hud == null) return;
            hud.SetAdaMessage(linea);
            if (escribiendo != null) StopCoroutine(escribiendo);
            if (hud.adaText != null && isActiveAndEnabled) escribiendo = StartCoroutine(Escribir(hud.adaText));
        }

        IEnumerator Escribir(TMP_Text texto)
        {
            texto.ForceMeshUpdate();
            int total = texto.textInfo.characterCount;
            for (float t = 0f; t * letrasPorSegundo < total; t += Time.unscaledDeltaTime)
            {
                texto.maxVisibleCharacters = Mathf.FloorToInt(t * letrasPorSegundo);
                yield return null;
            }
            texto.maxVisibleCharacters = 99999;
            escribiendo = null;
        }
    }

    /// <summary>Textos de Ada para los niveles 5 a 8 (GDD §7, §8.5-8.8, §9.5-9.8 y §14.1).</summary>
    public static class DialogosAda
    {
        const string Generica = "Ada: Sigamos adelante, UNIT-404.";

        static readonly string[] Inicios =
        {
            "Ada: Los mayas. Vuela entre las lianas y las copas de la selva; los glifos se esconden en los cenotes.",
            "Ada: Tenochtitlan, sobre el lago. Sigue la calzada hasta las chinampas y cuidado con las canoas.",
            "Ada: Machu Picchu. Aterriza en las terrazas; las hojas en el aire te marcan el viento.",
            "Ada: El Archivo. Aquí se guarda todo lo que la humanidad olvidó. No dejes que los ojos de tinta te vean.",
        };

        static readonly string[][] Pistas =
        {
            new[] { "Ada: Cruza la cancha del juego de pelota; los anillos de piedra te impulsan.",
                    "Ada: Camazotz vive en la Casa de los Murciélagos, bajo la pirámide. Después, la cima." },
            new[] { "Ada: El mercado está lleno de vigías. Vuela alto y no te detengas.",
                    "Ada: Tezcatlipoca espera en la cima del Templo Mayor. Después, el adoratorio." },
            new[] { "Ada: El puente de cuerda se balancea sobre el abismo; espera el momento justo.",
                    "Ada: Supay guarda la plaza del Intihuatana, al borde del abismo. Después, la cima." },
            new[] { "Ada: En el pasillo de tinta los charcos queman y las páginas vuelan. No te quedes quieto.",
                    "Ada: El Olvido está en el centro del Archivo. Es todo lo que hemos perdido; recuérdalo todo." },
        };

        // [nivel][fase - 1]: al aparecer el jefe y al empezar las fases 2 y 3.
        static readonly string[][] Jefes =
        {
            new[] { "Ada: ¡Camazotz! Esquiva su picada: si falla, choca contra el suelo y queda aturdido.",
                    "Ada: Ha apagado la caverna. Solo se le ve al chillar... o con la Onda de eco.",
                    "Ada: ¡Enjambres! Salen de las grietas; apártate y espera su picada." },
            new[] { "Ada: Tezcatlipoca. Cuando su espejo humea para recargar, queda inmóvil: ¡ataca entonces!",
                    "Ada: Se ha vuelto jaguar. Esquiva sus embestidas por los lados.",
                    "Ada: Sus espejos hacen rebotar los rayos. Rómpelos: le duele y acorta la pelea." },
            new[] { "Ada: Supay, señor del Uku Pacha. Sus ráfagas te empujan al vacío; no te acerques al borde.",
                    "Ada: La plaza se hunde y salen amarus. Cuando invoca, su tocado brilla: ¡golpéalo ahí!",
                    "Ada: Ha crecido. Mira las marcas de fuego en el suelo: ahí caerán las rocas ardientes." },
            new[] { "Ada: Toma la forma de los guardianes que venciste. Al cambiar de forma, la tinta se abre y deja ver su núcleo.",
                    "Ada: Cada vez cambia más rápido. Atento al núcleo entre una forma y otra.",
                    "Ada: Su forma real... me está borrando, y también tu interfaz. Recuerda tus vidas y tu combustible. Confío en ti." },
        };

        static readonly string[] Derrotas =
        {
            "Ada: Camazotz ha caído. Sube a la cima de la pirámide.",
            "Ada: El espejo humeante se apaga. Sube al adoratorio.",
            "Ada: Supay vuelve al Uku Pacha. Sube a la cima.",
            "Ada: El Olvido se deshace... Las páginas vuelven al Libro.",
        };

        static readonly string[] Fines =
        {
            "Ada: Escrito recuperado. Las sequías y la tala vaciaron sus ciudades; la selva lo recuerda.",
            "Ada: Escrito recuperado. Las chinampas daban alimento sin agotar la tierra.",
            "Ada: Escrito recuperado. Los andenes y los depósitos los preparaban para las heladas y las sequías.",
            "Ada: El Libro está completo, salvo la última página. Esa todavía no se ha escrito.",
        };

        static int I(int nivel) => nivel - 5;
        static bool Valido(int nivel) => nivel >= 5 && nivel <= 8;

        public static string Inicio(int nivel) => Valido(nivel) ? Inicios[I(nivel)] : Generica;
        public static string Pista(int nivel, int punto) =>
            Valido(nivel) && punto >= 1 && punto <= Pistas[I(nivel)].Length ? Pistas[I(nivel)][punto - 1] : Generica;
        public static string Jefe(int nivel, int fase) =>
            Valido(nivel) && fase >= 1 && fase <= 3 ? Jefes[I(nivel)][fase - 1] : Generica;
        public static string Derrota(int nivel) => Valido(nivel) ? Derrotas[I(nivel)] : Generica;
        public static string Fin(int nivel) => Valido(nivel) ? Fines[I(nivel)] : Generica;
    }
}
