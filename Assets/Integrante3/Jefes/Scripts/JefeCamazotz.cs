using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Camazotz (jefe 5, GDD §8.5), en la Casa de los Murciélagos.
    /// Fase 1: picadas y chillido que empuja. Fase 2: la caverna se apaga; solo se le ve al chillar o si la
    /// Onda de eco lo revela (IRevealable). Fase 3: invoca enjambres de murciélagos y sigue atacando en picada.
    /// Ventana de castigo: si falla la picada choca contra el suelo y queda aturdido.
    /// </summary>
    public class JefeCamazotz : JefeBase, IRevealable
    {
        [Header("Camazotz")]
        public float alturaVuelo = 6f;
        public float velocidadPicada = 16f;
        public float aturdidoTrasFallo = 3f;
        public Light luzArena;

        protected override string Prefijo => "CMZ_";
        protected override bool Vuela => true;

        Renderer[] cuerpo;
        bool oscuro, chillando;
        float reveladoHasta;
        float luzOriginal;
        Color ambienteOriginal;

        protected override void Awake()
        {
            base.Awake();
            cuerpo = GetComponentsInChildren<Renderer>();
            if (luzArena == null) luzArena = FindFirstObjectByType<Light>();
            if (luzArena != null) luzOriginal = luzArena.intensity;
            ambienteOriginal = RenderSettings.ambientLight;
        }

        protected override void Update()
        {
            base.Update();
            if (oscuro) Visible(chillando || Time.time < reveladoHasta);
        }

        public void Reveal(float segundos) => reveladoHasta = Time.time + segundos;

        protected override IEnumerator AlEmpezar()
        {
            Animar("Vuelo_Idle");
            yield return Carga(transform.position + Vector3.up * alturaVuelo, 5f);
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 3)
                for (int i = 0; i < 4; i++)
                    Invocar(transform.position + Random.insideUnitSphere * 2f, new Color(0.15f, 0.1f, 0.15f), 4f);

            yield return Picada();
            yield return Esperar(fase == 1 ? 1.2f : 0.8f);
            yield return Chillido();
            yield return Esperar(1f);
            if (fase >= 2) yield return Picada();
        }

        IEnumerator Picada()
        {
            Animar("Vuelo_Idle");
            Vector3 arriba = DentroDeArena(new Vector3(PosJugador.x, suelo + alturaVuelo, PosJugador.z));
            yield return Carga(arriba, 8f);
            MirarJugador();
            Animar("Picada");
            yield return Esperar(0.45f);                                   // anuncio: se pliega antes de caer
            Vector3 objetivo = DentroDeArena(new Vector3(PosJugador.x, suelo, PosJugador.z), 1f);
            bool acerto = false;
            yield return Carga(objetivo, velocidadPicada, t => acerto = t);
            if (!acerto) yield return VentanaDeCastigo(aturdidoTrasFallo, "Aturdido");   // choca contra las estalagmitas
            Animar("Vuelo_Idle");
            yield return Carga(new Vector3(transform.position.x, suelo + alturaVuelo, transform.position.z), 6f);
        }

        IEnumerator Chillido()
        {
            MirarJugador();
            Animar("Chillido");
            chillando = true;
            yield return Esperar(0.5f);
            Empujar(transform.position, 10f, 14f);
            yield return Esperar(0.9f);
            chillando = false;
        }

        protected override void AlCambiarFase(int fase)
        {
            if (fase != 2) return;
            oscuro = true;
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0.85f; return; }   // la noche de la arena apaga la caverna
            if (luzArena != null) luzArena.intensity = luzOriginal * 0.12f;
            RenderSettings.ambientLight = ambienteOriginal * 0.15f;
        }

        void Visible(bool v)
        {
            foreach (var r in cuerpo) if (r != null) r.enabled = v;
        }

        void Restaurar()
        {
            oscuro = false;
            Visible(true);
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0f; return; }
            if (luzArena != null) luzArena.intensity = luzOriginal;
            RenderSettings.ambientLight = ambienteOriginal;
        }

        protected override void AlReiniciar() => Restaurar();
        protected override void AlMorir() => Restaurar();
    }
}
