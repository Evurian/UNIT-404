using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unit404.Integrante3.Jefes;

namespace Unit404.Integrante3.Herramientas
{
    /// <summary>
    /// Genera las escenas en bloques grises de los niveles 5 a 8 con la misma receta que los niveles 1-4
    /// del Integrante 4 (skill unit404-generar-niveles): recorrido de ~190 m en +X con cinco zonas,
    /// 8 glifos, 2 puntos de control, arena del jefe, portal de llegada, límites y zona de caída.
    /// Las escenas se GENERAN: no se editan a mano, se cambia este script y se vuelve a construir.
    /// Vuelo 3D libre (camino de 8 m de fondo) en los cuatro niveles.
    /// </summary>
    public static class ConstructorNiveles
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        const string Jefes = "Assets/Integrante3/Jefes/";
        public const float ArenaInicioX = 120f, ArenaFinX = 160f;
        // Tamaño de los jefes 5-8, como los de los niveles 1-4 (Tiamat, Apofis, Cronos y Chiyou van a escala 3, de 7 a 12 m):
        // Camazotz 6 m (8,6 m de alas), Tezcatlipoca 7 m, Supay 7,5 m (11 m en la fase 3), El Olvido 6,6 m (14 m su forma real).
        public const float EscalaCamazotz = 2f, EscalaTezcatlipoca = 2.2f, EscalaSupay = 2.15f, EscalaOlvido = 2.2f;
        public const float ArenaFondo = 26f;                  // ancho de la arena en Z: algo más del triple que el camino, para pelear con espacio
        const float Fondo = 8f;                               // ancho del camino principal en Z
        const float CuevaFondo = 30f, CuevaAlto = 20f;        // caverna de Camazotz (nivel 5): ancho en Z y alto del techo

        static readonly Color Piedra = new Color(0.45f, 0.45f, 0.47f);
        static readonly Color Muro = new Color(0.56f, 0.53f, 0.48f);
        static readonly Color Madera = new Color(0.42f, 0.3f, 0.2f);
        static readonly Color Verde = new Color(0.25f, 0.45f, 0.25f);
        static readonly Color Agua = new Color(0.15f, 0.3f, 0.4f);

        [MenuItem("UNIT-404/Integrante 3/Crear niveles 5 a 8 (bloques grises)")]
        public static void ConstruirTodo()
        {
            Nivel5();
            Nivel6();
            Nivel7();
            Nivel8();
            AssetDatabase.SaveAssets();
        }

        // ---------------- Nivel 5: Mayas (la ciudad en la selva) ----------------
        public static void Nivel5()
        {
            var escena = NuevoNivel(new Color(0.42f, 0.6f, 0.55f), new Color(1f, 0.93f, 0.78f), 1.2f);
            var r = new GameObject("Nivel").transform;

            // 1. Selva (x 0-40): vuelo entre lianas y copas de árboles
            Suelo(r, "Suelo_Selva", 0f, 40f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float x = 8f + i * 9f, z = i % 2 == 0 ? -2.5f : 2.5f, alto = 5f + (i % 2) * 2f;
                Solido(r, "Tronco_" + (i + 1), x, alto / 2f, 1f, alto, Madera, z, 1f);
                Solido(r, "Copa_" + (i + 1), x, alto + 0.4f, 4f, 0.8f, Verde, z, 4f);
            }
            // las lianas se balancean de lado a lado, cruzando el camino (a lo largo chocaban con los anillos), con una
            // piedra atada en la punta
            Pendulo(r, "Liana_1", new Vector3(13f, 10f, 0f), 6f, 30f, 3.2f, 0f, eje: Vector3.right, piedra: true);
            Pendulo(r, "Liana_2", new Vector3(22f, 10f, 0f), 6f, 35f, 2.8f, 0.3f, eje: Vector3.right, piedra: true);
            Pendulo(r, "Liana_3", new Vector3(31f, 10f, 0f), 6f, 30f, 3.5f, 0.6f, eje: Vector3.right, piedra: true);
            Fragmentos(r, 4f, 36f, 5, 1.5f, 0f);
            Anillo(r, 18f, 6f); Anillo(r, 27f, 7.5f); Anillo(r, 37f, 6f);
            SenderoLateral(r, "Selva", 26f, 1f, 11f);
            Guardia(r, "Guerrero_Atlatl_6", new Vector3(30f, 1.5f, -3.5f));    // entre los troncos de la selva

            // 2. Plaza central (x 40-80): primer punto de control, guerreros con átlatl en lo alto
            Suelo(r, "Suelo_Plaza", 40f, 80f, 0f);
            for (int i = 0; i < 3; i++) Solido(r, "Terraza_Plaza_" + (i + 1), 62f, 1f + i * 2f, 10f - i * 3f, 2f, Muro, 2.5f, 3f - i * 0.4f);   // cada escalón algo más estrecho: sin caras coplanares
            Guardia(r, "Guerrero_Atlatl_1", new Vector3(62f, 7.5f, 2.5f));
            Guardia(r, "Guerrero_Atlatl_2", new Vector3(50f, 1.5f, -3f));
            Guardia(r, "Guerrero_Atlatl_3", new Vector3(72f, 1.5f, -2f));
            Solido(r, "Estela_Plaza", 46f, 1.5f, 1f, 3f, Muro, -3f, 1f);
            Fragmentos(r, 42f, 76f, 4, 1.5f, -2f);
            Etiquetado(r, "Checkpoint_1", "Checkpoint", PrimitiveType.Cube, new Vector3(78f, 2f, 0f), new Vector3(1f, 4f, Fondo), true);

            // 3. Cancha del juego de pelota (x 80-120): tramo de impulso con los anillos de piedra; un cenote
            Suelo(r, "Suelo_Cancha", 80f, 100f, 0f);
            Suelo(r, "Suelo_Cancha_2", 108f, 120f, 0f);
            Solido(r, "Cenote_Fondo", 104f, -6.5f, 8f, 1f, Agua, 0f, Fondo);
            Solido(r, "Muro_Cancha_N", 100f, 2f, 40f, 4f, Muro, -4.5f, 1f);
            Solido(r, "Muro_Cancha_S", 100f, 2f, 40f, 4f, Muro, 4.5f, 1f);
            Anillo(r, 88f, 3f); Anillo(r, 96f, 4f); Anillo(r, 112f, 3f);
            Guardia(r, "Guerrero_Atlatl_4", new Vector3(90f, 5.5f, -4.5f));    // vigías sobre los muros de la cancha
            Guardia(r, "Guerrero_Atlatl_5", new Vector3(110f, 5.5f, 4.5f));
            Movil(r, "Pelota_1", PrimitiveType.Sphere, new Vector3(92f, 0.6f, -3f), Vector3.one * 1.2f, new Vector3(0f, 0f, 6f), 3f);
            Movil(r, "Pelota_2", PrimitiveType.Sphere, new Vector3(115f, 0.6f, 3f), Vector3.one * 1.2f, new Vector3(0f, 0f, -6f), 3.5f);
            Fragmentos(r, 82f, 118f, 4, 1.5f, 0f);

            // 4. Casa de los Murciélagos, bajo la pirámide (x 120-160): segundo punto de control y arena de Camazotz
            // La caverna es amplia (CuevaFondo x CuevaAlto) para que la cámara 3D, que se acerca al chocar con un muro,
            // tenga sitio detrás del robot: con 16 x 12 m quedaba pegada a él.
            Solido(r, "Suelo_Casa_Murcielagos", 140f, -0.5f, 40f, 1f, Piedra, 0f, CuevaFondo);
            Solido(r, "Techo_Caverna", 140f, CuevaAlto + 0.5f, 40f, 1f, Piedra, 0f, CuevaFondo + 4f);
            foreach (int lado in new[] { -1, 1 })   // paredes de roca de la caverna
                Solido(r, "Muro_Caverna_" + (lado < 0 ? "S" : "N"), 140f, CuevaAlto / 2f, 40f, CuevaAlto, Muro, lado * (CuevaFondo / 2f + 0.5f), 1f);
            // frentes de roca a la entrada y a la salida: cierran la caverna alrededor de la boca del camino
            foreach (float xf in new[] { ArenaInicioX - 0.45f, ArenaFinX + 0.5f })
            {
                string n = xf < 140f ? "Entrada" : "Salida";
                float anchoLado = CuevaFondo / 2f - Fondo / 2f - 0.5f, altoBoca = 8f;
                foreach (int lado in new[] { -1, 1 })
                    Solido(r, "Muro_Frente_Caverna_" + n + "_" + (lado < 0 ? "S" : "N"), xf, CuevaAlto / 2f, 1f, CuevaAlto, Muro, lado * (Fondo / 2f + 0.5f + anchoLado / 2f), anchoLado);
                Solido(r, "Muro_Frente_Caverna_" + n + "_Dintel", xf, (altoBoca + CuevaAlto) / 2f, 1f, CuevaAlto - altoBoca, Muro, 0f, Fondo + 1f);
            }
            for (int i = 0; i < 6; i++)   // antorchas de la caverna en dos filas: iluminan las dos paredes por igual
            {
                var luz = new GameObject("Luz_Caverna_" + (i + 1)).AddComponent<Light>();
                luz.transform.SetParent(r, false);
                luz.transform.position = new Vector3(127f + (i % 3) * 13f, 10f, (i < 3 ? -1f : 1f) * CuevaFondo / 4f);
                luz.type = LightType.Point;
                luz.range = 22f;
                luz.intensity = 3f;
                luz.color = new Color(1f, 0.78f, 0.55f);
            }
            float[] zs = { -5.5f, -1.5f, 2.5f, 6f, -3.5f, 0.5f, 4.5f, -6f, 1.5f, -2.5f };
            // estalactitas y estalagmitas de roca volcánica con vetas de lava (EstalagmitasLava): irregulares y grandes,
            // destacan en la oscuridad de la caverna
            int entorno = Capa("Entorno");
            for (int i = 0; i < 10; i++)   // estalactitas por todo el techo, de varios largos (bien arriba: no tapan la cámara)
            {
                float largo = 3.5f + (i * 7 % 5) * 0.5f, ancho = 1.3f + (i % 3) * 0.2f;
                EstalagmitasLava.Crear(r, "Estalactita_" + (i + 1), new Vector3(125f + i * 3.4f, CuevaAlto, zs[i] * CuevaFondo / 16f), ancho, largo, true, i, "Obstaculo", entorno);
            }
            // estalagmitas junto a las paredes, entre las grietas de los murciélagos (S: x 127, 139, 151; N: 130, 142, 154)
            float[] xs = { 124.5f, 126f, 133f, 136f, 145f, 148f, 157f, 157.5f };
            float[] altos = { 4f, 5f, 5.5f, 3.6f, 3.5f, 6f, 6.5f, 4.5f }, anchos = { 2f, 2.2f, 2.6f, 1.8f, 1.8f, 2.6f, 2.8f, 2.2f };
            for (int i = 0; i < xs.Length; i++)
            {
                float z = (i % 2 == 0 ? -1f : 1f) * (CuevaFondo / 2f - 0.6f - anchos[i] * 0.45f);
                EstalagmitasLava.Crear(r, "Estalagmita_" + (i + 1), new Vector3(xs[i], 0f, z), anchos[i], altos[i], false, i + 2, null, entorno);
            }
            Etiquetado(r, "Checkpoint_2", "Checkpoint", PrimitiveType.Cube, new Vector3(124f, 2f, 0f), new Vector3(1f, 4f, CuevaFondo), true);
            var cmz = Comportamiento<JefeCamazotz>(Jefe(r, "Camazotz", "Camazotz/Modelos/Camazotz.fbx", new Vector3(148f, 0f, 0f), 3f, EscalaCamazotz), "Camazotz/Animacion/AC_Camazotz.controller");
            // vuela más alto y rodea más lejos (es el doble de grande), sin rozar las estalactitas (desde 14,5 m)
            cmz.alturaVuelo = 7f; cmz.alturaMinima = 5f; cmz.alturaMaxima = 8.5f; cmz.distanciaPicada = 10f;
            cmz.arenaMedioZ = CuevaFondo / 2f;   // vuela por toda la caverna, no solo por la franja del camino
            cmz.materialOjos = MaterialOjos(cmz.colorOjos);
            // ojos rojos con brillo suave desde la fase 1 (en la 2 se encienden del todo con materialOjos)
            OjosBrillantes(cmz.transform.Find("Modelo").gameObject, Jefes + "Camazotz/Materiales/M_Camazotz_Ojos_Suave.mat", cmz.colorOjos, 1.4f);
            // sus ojos (4 cm, hundidos bajo la frente) no se ven: un brillo rojo en cada cuenca, pegado a la cabeza
            cmz.brillosOjos = BrillosOjos(cmz.transform.Find("Modelo").gameObject, "DEF-spine.006", cmz.colorOjos);
            // fase 3: grietas en las dos paredes de la caverna, por donde salen los murciélagos
            var grietas = new System.Collections.Generic.List<Transform>();
            foreach (int lado in new[] { -1, 1 })
                foreach (float gx in new[] { 127f, 139f, 151f })
                    grietas.Add(Grieta(r, "Grieta_Murcielagos_" + (grietas.Count + 1), new Vector3(gx + (lado > 0 ? 3f : 0f), lado > 0 ? 6.5f : 7.2f, lado * (CuevaFondo / 2f - 0.03f)), lado));
            cmz.grietas = grietas.ToArray();
            cmz.prefabMurcielago = PrefabMurcielago(cmz.materialOjos);
            Fragmentos(r, 126f, 156f, 3, 1.5f, -3f);

            // 5. Cima de la pirámide (x 160-190): portal de llegada
            Suelo(r, "Suelo_Base_Piramide", 160f, 166f, 0f);
            for (int i = 0; i < 4; i++) Solido(r, "Terraza_Piramide_" + (i + 1), 178f + i * 1.85f, (i + 1), 26f - i * 4.3f, 2f, Muro, 0f, Fondo - i * 0.6f);   // sin caras coplanares entre escalones
            Portal(r, 185f, 5f);
            Fragmentos(r, 162f, 182f, 3, 6.5f, 0f);

            Glifos(r, new[] { new Vector3(8f, 6.6f, -2.5f), new Vector3(24f, 2f, 3f), new Vector3(46f, 4f, -3f), new Vector3(62f, 7f, 1.5f),
                              new Vector3(90f, 6f, 0f), new Vector3(104f, -5f, 0f), new Vector3(136f, 2f, 3f), new Vector3(170f, 4f, -3f) });
            Terminar(escena, new Vector3(2f, 2f, 0f), "Nivel5_Mayas");
        }

        // ---------------- Nivel 6: Aztecas (Tenochtitlan sobre el lago) ----------------
        public static void Nivel6()
        {
            var escena = NuevoNivel(new Color(0.5f, 0.66f, 0.8f), new Color(1f, 0.92f, 0.8f), 1.3f);
            var r = new GameObject("Nivel").transform;
            Decorado(r, "Lago", new Vector3(95f, -3f, 0f), new Vector3(220f, 0.2f, 60f), Agua);   // sin collider: caer al lago = zona de caída

            // 1. Calzada sobre el lago (x 0-40): entrada a la ciudad
            Solido(r, "Calzada", 20f, -0.5f, 40f, 1f, Piedra, 0f, 4f);
            Anillo(r, 12f, 4f, 3f); Anillo(r, 22f, 5f, -3f); Anillo(r, 33f, 4f);
            Fragmentos(r, 4f, 36f, 5, 1.5f, 0f);
            SenderoLateral(r, "Lago", 24f, 0f, -11f);

            // 2. Chinampas y canales (x 40-80): plataformas bajas, canoas a ras del agua, primer punto de control
            for (int i = 0; i < 5; i++)
                Solido(r, "Chinampa_" + (i + 1), 43f + i * 7f, -0.6f, 5f, 1.2f, Verde, i % 2 == 0 ? -1f : 1f, 7f);
            for (int i = 0; i < 4; i++)
                Movil(r, "Canoa_" + (i + 1), PrimitiveType.Cube, new Vector3(46.5f + i * 7f, 0.3f, -4f), new Vector3(1.2f, 0.6f, 3.5f), new Vector3(0f, 0f, 8f), 2f + i * 0.3f, i * 0.25f);
            Solido(r, "Embarcadero", 77f, -0.5f, 6f, 1f, Piedra);
            Guardia(r, "Guerrero_Aguila_7", new Vector3(50f, 1.5f, 1f));       // sobre las chinampas
            Guardia(r, "Guerrero_Jaguar_8", new Vector3(64f, 1.5f, 1f));
            Fragmentos(r, 42f, 76f, 4, 1.5f, 0f);
            Anillo(r, 60f, 4f);
            Etiquetado(r, "Checkpoint_1", "Checkpoint", PrimitiveType.Cube, new Vector3(78f, 2f, 0f), new Vector3(1f, 4f, Fondo), true);

            // 3. Mercado (x 80-120): muchos observadores entre los puestos; conviene pasar alto
            Suelo(r, "Suelo_Mercado", 80f, 120f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float x = 84f + i * 6f, z = i % 2 == 0 ? -2.5f : 2.5f;
                Solido(r, "Puesto_" + (i + 1), x, 0.75f, 3f, 1.5f, Madera, z, 2.5f);
                Guardia(r, (i % 2 == 0 ? "Guerrero_Aguila_" : "Guerrero_Jaguar_") + (i + 1), new Vector3(x, 1.5f, -z));   // guerreros águila y jaguar vigilan el mercado
            }
            Contaminacion(r, "Humo_Copal_1", new Vector3(92f, 2f, 0f), new Vector3(6f, 4f, Fondo));
            Contaminacion(r, "Humo_Copal_2", new Vector3(110f, 2f, 0f), new Vector3(6f, 4f, Fondo));
            Anillo(r, 90f, 7f); Anillo(r, 102f, 8f); Anillo(r, 114f, 7f);
            Fragmentos(r, 82f, 118f, 4, 7.5f, 0f);

            // 4. Escalinata y cima del Templo Mayor (x 120-160): segundo punto de control y arena de Tezcatlipoca
            for (int i = 0; i < 5; i++) Solido(r, "Escalinata_Templo_" + (i + 1), 121f + i * 2f, i + 1f, 2f, 2f * (i + 1), Muro);
            Solido(r, "Cima_Templo", 145f, 5f, 30f, 10f, Muro, 0f, ArenaFondo);
            Etiquetado(r, "Checkpoint_2", "Checkpoint", PrimitiveType.Cube, new Vector3(121f, 4f, 0f), new Vector3(1f, 4f, Fondo), true);
            var tzc = Comportamiento<JefeTezcatlipoca>(Jefe(r, "Tezcatlipoca", "Tezcatlipoca/Modelos/Tezcatlipoca.fbx", new Vector3(150f, 10f, 0f), 3.2f, EscalaTezcatlipoca), "Tezcatlipoca/Animacion/AC_Tezcatlipoca.controller");
            tzc.separacionEspejos = 5.5f;
            tzc.modeloGuerrero = tzc.transform.Find("Modelo").gameObject;
            tzc.animadorGuerrero = tzc.animator;
            tzc.modeloJaguar = ModeloExtra(tzc.transform, "Jaguar", "Tezcatlipoca/Modelos/Tezcatlipoca_Jaguar.fbx", 1.4f * EscalaTezcatlipoca);
            tzc.animadorJaguar = Animador(tzc.modeloJaguar, "Tezcatlipoca/Animacion/AC_Jaguar.controller");
            tzc.modeloJaguar.SetActive(false);
            var efectos = tzc.gameObject.AddComponent<HumoTezcatlipoca>();
            efectos.material = MaterialHumo();
            efectos.materialRayo = MaterialRayo();
            // ojos encendidos (en Blender eran emisivos: el FBX los trae como material normal) y espejo violeta
            OjosBrillantes(tzc.modeloGuerrero, Jefes + "Tezcatlipoca/Materiales/M_Tezca_Ojos.mat", new Color(1f, 0.75f, 0.4f));
            OjosBrillantes(tzc.modeloJaguar, Jefes + "Tezcatlipoca/Materiales/M_Jaguar_Ojos.mat", new Color(1f, 0.85f, 0.55f));
            EspejoBrillante(tzc.modeloGuerrero);
            Fragmentos(r, 134f, 156f, 3, 11.5f, -3f);

            // 5. Adoratorio (x 160-190): portal de llegada
            Solido(r, "Plataforma_Adoratorio", 175f, 5f, 30f, 10f, Muro);
            Solido(r, "Adoratorio_Tlaloc", 180f, 12f, 3f, 4f, new Color(0.3f, 0.45f, 0.7f), -3f, 2f);
            Solido(r, "Adoratorio_Huitzilopochtli", 180f, 12f, 3f, 4f, new Color(0.7f, 0.25f, 0.2f), 3f, 2f);
            Portal(r, 186f, 10f);
            Fragmentos(r, 162f, 176f, 2, 11.5f, 0f);

            Glifos(r, new[] { new Vector3(6f, 2f, 0f), new Vector3(24f, 1.5f, -11f), new Vector3(57f, 2f, 1f), new Vector3(70f, 6f, 0f),
                              new Vector3(96f, 2.5f, -2.5f), new Vector3(116f, 9f, 0f), new Vector3(140f, 11.5f, 3f), new Vector3(172f, 11.5f, -3f) });
            Terminar(escena, new Vector3(2f, 1.5f, 0f), "Nivel6_Aztecas");
        }

        // ---------------- Nivel 7: Incas (Machu Picchu) ----------------
        public static void Nivel7()
        {
            var escena = NuevoNivel(new Color(0.55f, 0.66f, 0.78f), new Color(1f, 0.95f, 0.85f), 1.25f);
            var r = new GameObject("Nivel").transform;

            // 1. Terrazas agrícolas (x 0-40): aterrizajes con viento lateral
            for (int i = 0; i < 5; i++)
                Solido(r, "Terraza_Agricola_" + (i + 1), 4f + i * 8f, (i + 1) / 2f, 8f, i + 1f, Verde);
            Viento(r, "Viento_1", new Vector3(14f, 5f, 0f), new Vector3(6f, 6f, Fondo), new Vector3(0f, 0f, 10f));
            Viento(r, "Viento_2", new Vector3(30f, 7f, 0f), new Vector3(6f, 6f, Fondo), new Vector3(0f, 0f, -10f));
            Anillo(r, 10f, 5f); Anillo(r, 22f, 6.5f); Anillo(r, 34f, 8f);
            Fragmentos(r, 4f, 36f, 5, 7f, 0f);
            Movil(r, "Roca_Terrazas", PrimitiveType.Sphere, new Vector3(26f, 14f, -2f), Vector3.one * 1.4f, new Vector3(0f, -9f, 0f), 4f);
            SenderoLateral(r, "Terrazas", 20f, 3f, -11f);
            Guardia(r, "Guerrero_Honda_6", new Vector3(36f, 6.5f, -2f));       // en la terraza más alta

            // 2. Sector urbano (x 40-80): casas de piedra, guerreros con honda, humo de ofrendas; primer punto de control
            Solido(r, "Suelo_Urbano", 60f, 2.5f, 40f, 5f, Piedra);
            for (int i = 0; i < 3; i++)
            {
                float x = 47f + i * 11f, z = i % 2 == 0 ? -2.5f : 2.5f;
                Solido(r, "Muro_Casa_" + (i + 1), x, 6.5f, 5f, 3f, Muro, z, 3f);
                Guardia(r, "Guerrero_Honda_" + (i + 1), new Vector3(x, 9.5f, z));
            }
            Guardia(r, "Guerrero_Honda_4", new Vector3(52.5f, 6.5f, 0f));     // en la calle, entre las casas
            Guardia(r, "Guerrero_Honda_5", new Vector3(74f, 6.5f, 2f));
            Contaminacion(r, "Humo_Ofrenda", new Vector3(71f, 7f, 0f), new Vector3(5f, 4f, Fondo));
            Anillo(r, 64f, 11f);
            Fragmentos(r, 42f, 76f, 4, 6.5f, 0f);
            Etiquetado(r, "Checkpoint_1", "Checkpoint", PrimitiveType.Cube, new Vector3(78f, 7f, 0f), new Vector3(1f, 4f, Fondo), true);

            // 3. Puente de cuerda sobre el abismo (x 80-120): tablones que se balancean y rocas de Huayna Picchu
            for (int i = 0; i < 5; i++)
            {
                var tablon = Solido(r, "Puente_Tablon_" + (i + 1), 84f + i * 8f, 4.8f, 7.6f, 0.4f, Madera, 0f, 3f);
                var p = tablon.AddComponent<ObstaculoPendulo>();
                p.eje = Vector3.right; p.angulo = 10f; p.periodo = 2.6f; p.desfase = i * 0.2f;
            }
            Movil(r, "Roca_Huayna_1", PrimitiveType.Sphere, new Vector3(91f, 15f, 0f), Vector3.one * 1.4f, new Vector3(0f, -9f, 0f), 4.5f);
            Movil(r, "Roca_Huayna_2", PrimitiveType.Sphere, new Vector3(107f, 15f, 0f), Vector3.one * 1.4f, new Vector3(0f, -9f, 0f), 5f, 0.5f);
            Viento(r, "Viento_Abismo", new Vector3(100f, 6f, 0f), new Vector3(8f, 6f, Fondo), new Vector3(0f, 0f, 8f));
            Anillo(r, 88f, 8f); Anillo(r, 112f, 8f);
            Fragmentos(r, 82f, 118f, 4, 6.5f, 0f);

            // 4. Intihuatana (x 120-160): segundo punto de control y arena de Supay
            Solido(r, "Plaza_Intihuatana", 140f, 2.5f, 40f, 5f, Piedra, 0f, ArenaFondo);
            Solido(r, "Columna_Intihuatana", 128f, 6.5f, 1f, 3f, Muro, 3f, 1f);
            Etiquetado(r, "Checkpoint_2", "Checkpoint", PrimitiveType.Cube, new Vector3(122f, 7f, 0f), new Vector3(1f, 4f, Fondo), true);
            var spy = Comportamiento<JefeSupay>(Jefe(r, "Supay", "Supay/Modelos/Supay.fbx", new Vector3(148f, 5f, 0f), 3.5f, EscalaSupay), "Supay/Animacion/AC_Supay.controller");
            spy.escalaFase3 = 1.5f;
            spy.prefabAmaru = PrefabAmaru();
            // fuego: puntas del tridente, bolas de fuego, rocas ardientes, ráfaga y brasas del Uku Pacha
            var fuego = spy.GetComponent<FuegoSupay>();
            if (fuego == null) fuego = spy.gameObject.AddComponent<FuegoSupay>();
            var bocanada = TexturaBocanada(Jefes + "Supay/Texturas/T_Bocanada.png");
            fuego.materialFuego = MaterialParticulas(Jefes + "Supay/Materiales/M_Fuego.mat", bocanada, true);
            fuego.materialHumo = MaterialParticulas(Jefes + "Supay/Materiales/M_Humo_Supay.mat", bocanada, false);
            fuego.materialNucleo = MaterialBrillo();
            fuego.materialRoca = MaterialRocaArdiente();
            Fragmentos(r, 132f, 156f, 3, 6.5f, -3f);

            // 5. Cima (x 160-190): portal de llegada
            for (int i = 0; i < 3; i++) Solido(r, "Escalon_Cima_" + (i + 1), 175f + i * 1.85f, (6f + i * 1.5f) / 2f, 30f - i * 4.3f, 6f + i * 1.5f, Muro, 0f, Fondo - i * 0.6f);   // sin caras coplanares
            Portal(r, 186f, 9f);
            Anillo(r, 168f, 13f);
            Fragmentos(r, 162f, 180f, 3, 10.5f, 0f);

            Glifos(r, new[] { new Vector3(4f, 2.5f, 3f), new Vector3(20f, 4.5f, -11f), new Vector3(36f, 7f, -3f), new Vector3(58f, 9f, 0f),
                              new Vector3(100f, 3f, 0f), new Vector3(116f, 9f, 3f), new Vector3(128f, 9f, 3f), new Vector3(176f, 10.5f, -3f) });
            Terminar(escena, new Vector3(2f, 2.5f, 0f), "Nivel7_Incas");
        }

        // ---------------- Nivel 8: el Archivo de El Olvido ----------------
        public static void Nivel8()
        {
            var escena = NuevoNivel(new Color(0.08f, 0.07f, 0.11f), new Color(0.75f, 0.7f, 1f), 0.7f);
            var r = new GameObject("Nivel").transform;
            var estante = new Color(0.3f, 0.22f, 0.16f);
            var tinta = new Color(0.02f, 0.02f, 0.03f);
            var papel = new Color(0.88f, 0.82f, 0.68f);

            // 1. Entrada del Archivo (x 0-40): vuelo entre estanterías que se desplazan
            Suelo(r, "Suelo_Entrada", 0f, 40f, 0f);
            for (int i = 0; i < 4; i++)
                Movil(r, "Estanteria_Movil_" + (i + 1), PrimitiveType.Cube, new Vector3(10f + i * 8f, 3.5f, i % 2 == 0 ? -2.5f : 2.5f), new Vector3(1.5f, 7f, 3f), new Vector3(0f, 0f, i % 2 == 0 ? 5f : -5f), 1.5f, i * 0.3f);
            Anillo(r, 14f, 8.5f); Anillo(r, 30f, 8.5f);
            Fragmentos(r, 4f, 36f, 5, 1.5f, 0f);
            SenderoLateral(r, "Archivo", 22f, 0f, 11f);

            // 2. Sala de las páginas (x 40-80): páginas que vuelan en corrientes de aire; primer punto de control
            Suelo(r, "Suelo_Sala_Paginas", 40f, 80f, 0f);
            for (int i = 0; i < 5; i++)
                Movil(r, "Pagina_Voladora_" + (i + 1), PrimitiveType.Cube, new Vector3(44f + i * 7f, 2f + (i % 3) * 2f, -3f), new Vector3(1f, 1.4f, 0.05f), new Vector3(2f, 2f, 6f), 2.5f, i * 0.2f);
            Guardia(r, "Ojo_Tinta_4", new Vector3(52f, 5.6f, 4.5f));          // ojos que rondan la sala de las páginas
            Guardia(r, "Ojo_Tinta_5", new Vector3(68f, 7.1f, -4.5f));
            Viento(r, "Corriente_1", new Vector3(52f, 4f, 0f), new Vector3(6f, 8f, Fondo), new Vector3(0f, 8f, 0f));
            Viento(r, "Corriente_2", new Vector3(68f, 4f, 0f), new Vector3(6f, 8f, Fondo), new Vector3(0f, -6f, 0f));
            Anillo(r, 60f, 5f);
            Fragmentos(r, 42f, 76f, 4, 1.5f, 2f);
            Etiquetado(r, "Checkpoint_1", "Checkpoint", PrimitiveType.Cube, new Vector3(78f, 2f, 0f), new Vector3(1f, 4f, Fondo), true);

            // 3. Pasillo de tinta (x 80-120): charcos de tinta (Contaminacion) y ojos de tinta en las estanterías
            Suelo(r, "Suelo_Pasillo", 80f, 120f, 0f);
            Solido(r, "Estanteria_N", 100f, 4f, 40f, 8f, estante, -4.5f, 1f);
            Solido(r, "Estanteria_S", 100f, 4f, 40f, 8f, estante, 4.5f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float x = 86f + i * 12f;
                Decorado(r, "Charco_Tinta_" + (i + 1), new Vector3(x, 0.02f, i % 2 == 0 ? -1.5f : 1.5f), new Vector3(5f, 0.04f, 3f), tinta);
                Contaminacion(r, "Charco_Tinta_Zona_" + (i + 1), new Vector3(x, 0.75f, i % 2 == 0 ? -1.5f : 1.5f), new Vector3(5f, 1.5f, 3f));
                Guardia(r, "Ojo_Tinta_" + (i + 1), new Vector3(x + 4f + i * 0.7f, 4.4f + (i * 0.7f) % 1.2f, i % 2 == 0 ? 3.6f : -3.6f));   // alturas distintas
            }
            Movil(r, "Pagina_Voladora_6", PrimitiveType.Cube, new Vector3(94f, 3f, -2f), new Vector3(1f, 1.4f, 0.05f), new Vector3(0f, 2f, 4f), 2.5f);
            Movil(r, "Pagina_Voladora_7", PrimitiveType.Cube, new Vector3(110f, 4f, 2f), new Vector3(1f, 1.4f, 0.05f), new Vector3(0f, -2f, -4f), 2.8f);
            Anillo(r, 92f, 4f); Anillo(r, 108f, 5f);
            Fragmentos(r, 82f, 118f, 4, 3.5f, 0f);

            // 4. Centro del Archivo (x 120-160): el Libro gigante abierto como suelo y la arena de El Olvido
            Solido(r, "Suelo_Centro_Archivo", 140f, -0.5f, 40f, 1f, null, 0f, ArenaFondo);
            var libro = LibroOlvido(r, new Vector3(148f, 0f, 0f));   // el Libro gigante (modelo 3D) bajo El Olvido
            Etiquetado(r, "Checkpoint_2", "Checkpoint", PrimitiveType.Cube, new Vector3(122f, 2.5f, 0f), new Vector3(1f, 4f, Fondo), true);
            var olv = Comportamiento<JefeOlvido>(Jefe(r, "El_Olvido", "El_Olvido/Modelos/OLV_Masa.fbx", new Vector3(148f, 1f, 0f), 3f, EscalaOlvido), "El_Olvido/Animacion/AC_Olvido_Masa.controller");
            olv.masa = olv.transform.Find("Modelo").gameObject;
            var zona = libro.GetComponent<Renderer>().bounds;
            zona.Expand(new Vector3(-4f, 0f, -4f));   // margen para que el cuerpo no asome por el borde
            olv.zonaLibro = zona;
            Physics.SyncTransforms();
            if (Physics.Raycast(new Vector3(148f, 5f, 0f), Vector3.down, out RaycastHit sobreLibro, 10f, LayerMask.GetMask("Entorno"), QueryTriggerInteraction.Ignore))
                olv.transform.position = new Vector3(148f, sobreLibro.point.y, 0f);   // de pie sobre las páginas
            olv.animadorMasa = olv.animator;
            // sus ataques ya no son esferas: tinta, veneno, humo, rocas y páginas (TintaAtaques)
            var efectos = olv.GetComponent<TintaAtaques>();
            if (efectos == null) efectos = olv.gameObject.AddComponent<TintaAtaques>();
            efectos.materialTinta = MaterialParticulas(Jefes + "El_Olvido/Materiales/M_Olvido_Particulas.mat", TexturaBocanada(Jefes + "Supay/Texturas/T_Bocanada.png"), false);
            efectos.materialBrillo = MaterialBrillo();
            efectos.materialPagina = MaterialPaginaVolando();
            efectos.materialRoca = MaterialRocaTinta();
            efectos.materialMancha = MaterialManchaTinta();
            efectos.materialLetras = MaterialParticulas(Jefes + "El_Olvido/Materiales/M_Olvido_Letras.mat", TexturaLetras(), false);
            efectos.materialRayo = MaterialParticulas("Assets/Integrante3/Niveles/Materiales/M_Rayo_Tinta.mat", null, true);   // tormenta de la fase 3
            Tinta(olv.masa, 3f * EscalaOlvido, false, 1.4f);
            olv.formaReal = ModeloExtra(olv.transform, "FormaReal", "El_Olvido/Modelos/OLV_Forma.fbx", olv.altoFormaReal * EscalaOlvido);   // el doble que la masa (14 m)
            olv.animadorForma = Animador(olv.formaReal, "El_Olvido/Animacion/AC_Olvido_Forma.controller");
            Tinta(olv.formaReal, 4f * EscalaOlvido, true, 1f);
            // la forma real apoya donde la masa: colocada con la pose del FBX quedaba medio metro por encima en su reposo
            olv.formaReal.transform.position += Vector3.down * (PieEnReposo(olv.formaReal, olv.animadorForma) - PieEnReposo(olv.masa, olv.animadorMasa));
            olv.formaReal.SetActive(false);
            // cada forma, del tamaño de su jefe (metros del mundo)
            (string nombre, string fbx, string ac, string prefijo, float alto)[] guardianes =
            {
                ("Camazotz", "Camazotz/Modelos/Camazotz.fbx", "Camazotz/Animacion/AC_Camazotz.controller", "CMZ_", 3f * EscalaCamazotz),
                ("Tezcatlipoca", "Tezcatlipoca/Modelos/Tezcatlipoca.fbx", "Tezcatlipoca/Animacion/AC_Tezcatlipoca.controller", "TZC_", 3.2f * EscalaTezcatlipoca),
                ("Supay", "Supay/Modelos/Supay.fbx", "Supay/Animacion/AC_Supay.controller", "SPY_", 3.5f * EscalaSupay),
            };
            foreach (var g in guardianes)
            {
                var forma = olv.formas.First(f => f.guardian == g.nombre);
                forma.modelo = ModeloExtra(olv.transform, "Forma_" + g.nombre, g.fbx, g.alto);
                forma.prefijo = g.prefijo;
                Animador(forma.modelo, g.ac);
                Tinta(forma.modelo, g.alto, true, 1f);
                forma.modelo.SetActive(false);
            }
            // Tiamat, Apofis, Cronos y Chiyou: los modelos del Integrante 2 (solo se leen sus FBX, controladores y prefabs),
            // cubiertos de tinta y con sus propios clips (prefijo vacío: Idle, Chorro, Veneno, Coz, Tajo...).
            // del tamaño con que salen en sus niveles (escala 3 en las escenas del Integrante 4)
            (string nombre, float alto)[] ajenos = { ("Tiamat", 10.2f), ("Apofis", 12.4f), ("Cronos", 7.5f), ("Chiyou", 7.7f) };
            foreach (var g in ajenos)
            {
                string dir = "Assets/Integrante2/Modelos/" + g.nombre + "/";
                var forma = olv.formas.First(f => f.guardian == g.nombre);
                forma.modelo = ModeloGuardian(olv.transform, "Forma_" + g.nombre, dir + g.nombre + ".fbx", "Assets/Integrante2/Prefabs/" + g.nombre + ".prefab", g.alto);
                if (forma.modelo == null) continue;                  // sin el modelo, la masa de tinta hace su ataque
                forma.prefijo = "";
                var animG = Animador(forma.modelo, dir + g.nombre + ".controller");
                // de pie sobre el Libro en su Idle (Apofis alza el cuerpo en su Idle: medido en la pose del FBX flotaba)
                forma.modelo.transform.position += Vector3.down * (PieEnReposo(forma.modelo, animG, "Idle") - olv.transform.position.y);
                // el Libro está abierto: las páginas suben desde el lomo, así que lo que se extiende a los lados (las espiras de
                // Apofis, la cola de Tiamat) se hundía en ellas; se sube lo justo para que nada quede bajo las páginas
                forma.modelo.transform.position += Vector3.up * HundidoEnElLibro(forma.modelo, animG, "Idle");
                Tinta(forma.modelo, g.alto, true, 1f);
                forma.modelo.SetActive(false);
            }
            Fragmentos(r, 128f, 156f, 3, 2.5f, -5f);

            // 5. Libro restaurado (x 160-190): portal de llegada y final del juego
            Suelo(r, "Suelo_Final", 162f, 190f, 0f);
            Solido(r, "Atril_Libro_Restaurado", 178f, 0.75f, 2f, 1.5f, estante, 3f, 2f);
            Portal(r, 185f, 0f);
            Anillo(r, 170f, 4f);
            Fragmentos(r, 164f, 182f, 3, 1.5f, 0f);

            Glifos(r, new[] { new Vector3(6f, 2f, 3f), new Vector3(22f, 1.5f, 11f), new Vector3(48f, 7f, 0f), new Vector3(72f, 2f, -3f),
                              new Vector3(100f, 6.5f, 0f), new Vector3(116f, 2f, 0f), new Vector3(140f, 6f, 0f), new Vector3(178f, 2.2f, 3f) });
            Terminar(escena, new Vector3(2f, 1.5f, 0f), "Nivel8_Archivo");
        }

        // ======================= Escena, jugador, límites =======================

        static Scene NuevoNivel(Color cielo, Color sol, float intensidad)
        {
            var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = cielo;
            cam.transform.position = new Vector3(-6f, 4f, -9f);
            var luz = Object.FindFirstObjectByType<Light>();
            luz.color = sol;
            luz.intensity = intensidad;
            luz.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = cielo;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 140f;
            return escena;
        }

        const string PrefabJugador = "Assets/Integrante1/Prefabs/UNIT-404.prefab";
        const string PrefabHud = "Assets/Integrante4/Prefabs/HUD.prefab";

        static void Terminar(Scene escena, Vector3 inicio, string nombre)
        {
            var start = new GameObject("PlayerStart").transform;
            start.position = inicio;
            int nivel = nombre[5] - '0';

            Jugador(escena, inicio, nivel);
            Limites(start);
            Props(nombre.Substring(nombre.IndexOf('_') + 1));
            Vestir(nombre.Substring(nombre.IndexOf('_') + 1));
            Elementos(nombre.Substring(nombre.IndexOf('_') + 1));
            CrearEnemigos.Insertar(nivel);          // personajes, visión y EnemigoHumano en las cápsulas Observador
            Paisaje(nombre.Substring(nombre.IndexOf('_') + 1));
            VidaAmbiente(nombre.Substring(nombre.IndexOf('_') + 1));
            DetallesSuelo(nombre.Substring(nombre.IndexOf('_') + 1));
            SombrasContacto();
            SuelosPeligro(nombre.Substring(nombre.IndexOf('_') + 1));
            ParedesTransparentes();
            Interfaz(nivel, nombre);

            System.IO.Directory.CreateDirectory(Carpeta);
            EditorSceneManager.SaveScene(escena, Carpeta + nombre + ".unity");
            Debug.Log("Integrante 3: escena " + nombre + " generada");
        }

        // El robot del Integrante 1 en PlayerStart, como hace su InsertarJugador con los niveles 1-4:
        // LevelSettings en modo 3D, CameraFollow siguiéndolo y un solo AudioListener.
        static void Jugador(Scene escena, Vector3 inicio, int nivel)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabJugador);
            if (prefab == null) { Debug.LogError("Integrante 3: no está el prefab del jugador en " + PrefabJugador); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            go.transform.position = inicio;

            var ajustes = new GameObject("LevelSettings").AddComponent<LevelSettings>();
            ajustes.mode = FlightMode.Mode3D;
            ajustes.levelNumber = nivel;

            var cam = Camera.main;
            var seguir = cam.GetComponent<CameraFollow>() ?? cam.gameObject.AddComponent<CameraFollow>();
            seguir.target = go.transform;
            foreach (var oido in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (oido.gameObject != cam.gameObject) Object.DestroyImmediate(oido);
        }

        // Interfaz del Integrante 4, la misma que en los niveles 1-4 y que su "Completar interfaz de niveles 5-8": HUD,
        // pausa, narradora Ada (hoja de resumen, mensajes de Ada en los puntos de control, logros y transición de cultura),
        // pantalla "Sistema caído" con sus puntos de reaparición, barra de vida del jefe y minimapa. Así cada escena sale
        // completa del constructor y no hay que pasarle herramientas después.
        static void Interfaz(int nivel, string nombre)
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabHud);
            GameObject hudGo = hud != null ? (GameObject)PrefabUtility.InstantiatePrefab(hud) : null;
            var pausa = FlowSceneBuilder.AddPauseMenu();
            FlowSceneBuilder.AddNarrator(nivel, Unit404.Integrante4.Core.SceneFlow.Next(nombre));
            // los diálogos de Ada del Integrante 4 solo llegan al nivel 4: los de 5 a 8 los dice AdaNiveles
            var narrador = GameObject.Find("LevelNarrator");
            if (narrador != null) narrador.AddComponent<AdaNiveles>().nivel = nivel;

            var caida = FlowSceneBuilder.AddFallScreen(nivel);
            caida.playerStart = GameObject.Find("PlayerStart").transform;
            caida.checkpoints = GameObject.FindGameObjectsWithTag("Checkpoint").Select(c => c.transform).OrderBy(c => c.position.x).ToArray();
            caida.arenaStartX = ArenaInicioX;
            caida.arenaEndX = ArenaFinX;
            var puerta = new GameObject("PuertaArena").transform;   // donde reaparece si cae dentro de la arena
            Physics.SyncTransforms();
            // el primer suelo de arriba abajo, saltando el techo de los límites y el de la caverna (si no, reaparecía encima)
            float yPuerta = Physics.RaycastAll(new Vector3(ArenaInicioX + 2f, 60f, 0f), Vector3.down, 120f, LayerMask.GetMask("Entorno"), QueryTriggerInteraction.Ignore)
                .Where(g => g.transform.root.name != "Limites" && !g.collider.name.StartsWith("Techo"))
                .OrderBy(g => g.distance).Select(g => (float?)g.point.y).FirstOrDefault() ?? 0f;
            puerta.position = new Vector3(ArenaInicioX + 2f, yPuerta + 1f, 0f);
            caida.arenaDoor = puerta;
            // encierro: mientras el jefe pelea no se puede salir de la arena (como el PuertaArena del Integrante 2)
            var encierro = new GameObject("EncierroArena").AddComponent<Unit404.Integrante3.Jefes.EncierroArena>();
            encierro.jefe = GameObject.FindWithTag("Jefe").GetComponent<Unit404.Integrante3.Jefes.JefeBase>();
            encierro.materialBarrera = MaterialBarrera();
            if (nivel == 5) { encierro.anchoCortina = Fondo + 1f; encierro.altoCortina = 9f; }   // la boca de la caverna (sin pisar la roca)
            pausa.fallScreen = caida;

            CanvasGroup grupo = null;
            if (hudGo != null)
            {
                grupo = hudGo.GetComponent<CanvasGroup>();
                if (grupo == null) grupo = hudGo.AddComponent<CanvasGroup>();   // la barra lo borra en la pelea final
                if (nivel == 8) hudGo.AddComponent<Unit404.Integrante3.Jefes.BorradoInterfaz>();   // y El Olvido, pieza a pieza
            }
            FlowSceneBuilder.AddBossBar(nivel, grupo);
            Minimapa(nivel);

            var circulo = GameObject.Find("CirculoLlegada");                    // color de la cultura, como ApplyPalette
            if (circulo != null && ColorUtility.TryParseHtmlString(Unit404.Integrante4.Core.CulturePalette.AccentHex(nivel), out Color acento))
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Circulo_Llegada" };
                m.SetColor("_BaseColor", acento * 1.6f);
                circulo.GetComponent<Renderer>().sharedMaterial = m;
            }
        }

        // Vida ambiental como la de los niveles 1-4 (AmbientDrift del Integrante 4, que acompaña a la cámara y nunca toca el
        // juego): aves cruzando a media distancia y motas en el aire, propias de cada cultura. Usa su sprite de ave y su
        // material de motas ya generados (Integrante4/Art/Generado), sin volver a crearlos.
        static void VidaAmbiente(string cultura)
        {
            var raiz = new GameObject("VidaAmbiente").transform;
            var limite = GameObject.Find("Limites_Derecha");
            float borde = limite != null ? limite.GetComponent<Collider>().bounds.min.z : 12f;
            float cx = 95f;
            var rnd = new System.Random(cultura.GetHashCode() & 0xFFFF);

            // aves: guacamayas en la selva, garzas sobre el lago, cóndores sobre el valle; en el Archivo no hay cielo
            var ave = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Integrante4/Art/Generado/Ave.png");
            int aves = 0; Color color = Color.white; float tam = 2.4f, alto = 20f, aleteo = 0.45f, ritmo = 7f, vel = 3f;
            switch (cultura)
            {
                case "Mayas": aves = 6; color = new Color(0.85f, 0.2f, 0.12f); tam = 1.8f; alto = 16f; ritmo = 9f; break;
                case "Aztecas": aves = 5; color = new Color(0.95f, 0.95f, 0.92f); tam = 2.4f; alto = 14f; break;
                case "Incas": aves = 3; color = new Color(0.12f, 0.11f, 0.12f); tam = 5f; alto = 26f; aleteo = 0.12f; ritmo = 2f; vel = 1.6f; break;
            }
            for (int i = 0; ave != null && i < aves; i++)
            {
                var go = new GameObject("Ave_" + (i + 1), typeof(SpriteRenderer), typeof(AmbientDrift));
                go.transform.SetParent(raiz, false);
                float lado = i % 2 == 0 ? 1f : -1f;
                go.transform.position = new Vector3(cx - 60f + i * (120f / Mathf.Max(1, aves - 1)), alto + (float)rnd.NextDouble() * 10f, lado * (borde + 50f + (float)rnd.NextDouble() * 50f));
                go.transform.localScale = new Vector3(tam, tam * 0.66f, 1f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ave; sr.color = color; sr.sortingOrder = -10;
                var d = go.GetComponent<AmbientDrift>();
                d.followFactor = 0.9f; d.drift = vel + (float)rnd.NextDouble() * vel * 0.7f; d.wrapHalfWidth = 90f;
                d.flapAmount = aleteo; d.flapSpeed = ritmo + (float)rnd.NextDouble() * 3f; d.faceCamera = true;
            }

            // motas: polen y luciérnagas en la selva, bruma del lago, polvo de la cresta y ceniza de páginas en el Archivo
            Color mota; float t0, t1, caer, viento; int ritmoMotas;
            switch (cultura)
            {
                case "Mayas": mota = new Color(0.85f, 1f, 0.55f, 0.7f); t0 = 0.04f; t1 = 0.1f; caer = 0f; viento = 0.3f; ritmoMotas = 35; break;
                case "Aztecas": mota = new Color(0.9f, 0.95f, 1f, 0.45f); t0 = 0.05f; t1 = 0.12f; caer = 0f; viento = 0.9f; ritmoMotas = 30; break;
                case "Incas": mota = new Color(0.92f, 0.85f, 0.7f, 0.5f); t0 = 0.03f; t1 = 0.08f; caer = 0f; viento = 2f; ritmoMotas = 55; break;
                default: mota = new Color(0.7f, 0.6f, 0.95f, 0.6f); t0 = 0.04f; t1 = 0.11f; caer = 0.04f; viento = 0.15f; ritmoMotas = 40; break;
            }
            var aire = new GameObject("Aire");
            aire.transform.SetParent(raiz, false);
            aire.transform.position = new Vector3(cx, 5f, 0f);
            var ps = aire.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 14f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(t0, t1);
            main.startColor = mota; main.maxParticles = 600; main.prewarm = true;
            main.gravityModifier = caer; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = ps.emission; emision.rateOverTime = ritmoMotas;
            var forma = ps.shape; forma.shapeType = ParticleSystemShapeType.Box; forma.scale = new Vector3(80f, 12f, 26f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(viento * 0.5f, viento * 1.4f);
            v.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.2f);
            v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var ruido = ps.noise; ruido.enabled = true; ruido.strength = 0.35f; ruido.frequency = 0.25f;
            aire.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Integrante4/Art/Generado/Aire.mat");
            var deriva = aire.AddComponent<AmbientDrift>();
            deriva.followFactor = 1f; deriva.drift = 0f; deriva.wrapHalfWidth = 0f;

            if (cultura != "Archivo") Cielo(raiz, cultura, borde, cx, rnd);
        }

        // Nubes en dos bandas a los dos lados y el sol bajo sobre el horizonte, como el SkyLife del Integrante 4 (sus sprites
        // Nube y Sol, sin regenerarlos), teñidas hacia la bruma de la cultura para que se fundan con el fondo. Detrás de las
        // montañas del paisaje lejano. La noche de la arena las desvanece (AmbienteArena.cielo).
        static void Cielo(Transform raiz, string cultura, float borde, float cx, System.Random rnd)
        {
            const string gen = "Assets/Integrante4/Art/Generado/";
            var nube = AssetDatabase.LoadAssetAtPath<Sprite>(gen + "Nube.png");
            var solSprite = AssetDatabase.LoadAssetAtPath<Sprite>(gen + "Sol.png");
            if (nube == null || !Ambientes.TryGetValue(cultura, out Ambiente amb)) return;
            var sprites = new System.Collections.Generic.List<SpriteRenderer>();
            float base0 = cultura == "Incas" ? 70f : 48f;        // en los Andes el cielo empieza por encima de la cordillera
            foreach (int lado in new[] { 1, -1 })
                for (int i = 0; i < 9; i++)
                {
                    var go = new GameObject("Nube_" + (lado > 0 ? "D" : "I") + "_" + i, typeof(SpriteRenderer), typeof(AmbientDrift));
                    go.transform.SetParent(raiz, false);
                    float w = 70f + (float)rnd.NextDouble() * 70f, banda = i % 2;
                    go.transform.position = new Vector3(cx - 110f + i * (220f / 9f) + (float)rnd.NextDouble() * 12f, base0 + banda * 26f + (float)rnd.NextDouble() * 20f,
                                                        lado * (borde + 320f + (float)rnd.NextDouble() * 80f));
                    go.transform.localScale = new Vector3(w, w * 0.34f, 1f);
                    go.transform.rotation = lado > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.sprite = nube; sr.sortingOrder = -20;
                    sr.color = Color.Lerp(Color.white, amb.bruma, 0.3f + 0.2f * banda);
                    sprites.Add(sr);
                    var d = go.GetComponent<AmbientDrift>();
                    d.followFactor = 0.93f; d.drift = 0.35f + (float)rnd.NextDouble() * 0.5f; d.wrapHalfWidth = 130f; d.faceCamera = true;
                }
            if (solSprite != null)
            {
                var sol = new GameObject("Sol_Decorado", typeof(SpriteRenderer), typeof(AmbientDrift));
                sol.transform.SetParent(raiz, false);
                sol.transform.position = new Vector3(cx + 55f, base0 + 22f, borde + 420f);
                sol.transform.localScale = Vector3.one * 150f;
                var ssr = sol.GetComponent<SpriteRenderer>();
                ssr.sprite = solSprite; ssr.sortingOrder = -30;
                ssr.color = new Color(1f, 0.96f, 0.85f);
                sprites.Add(ssr);
                var sd = sol.GetComponent<AmbientDrift>();
                sd.followFactor = 0.985f; sd.drift = 0f; sd.wrapHalfWidth = 0f; sd.faceCamera = true;
            }
            var noche = Object.FindFirstObjectByType<AmbienteArena>();
            if (noche != null) noche.cielo = sprites.ToArray();
        }

        // Detalles en el suelo visible fuera del camino, como el primer plano 3D del Integrante 4 (rocas, matojos con su malla
        // Matojo y arbustos), pero propios de cada cultura: suelo de selva, lirios y tules sobre el lago, ichu dorado y rocas en
        // el valle del Urubamba, pilas de libros y páginas sueltas en el Archivo. Sin colliders; nunca bajo una pieza del nivel
        // ni delante de la primera capa del paisaje.
        static void DetallesSuelo(string cultura)
        {
            if (!Ambientes.TryGetValue(cultura, out Ambiente amb)) return;
            var limite = GameObject.Find("Limites_Derecha");
            if (limite == null) return;
            float borde = limite.GetComponent<Collider>().bounds.min.z;
            var ini = GameObject.Find("Limites_Inicio").GetComponent<Collider>().bounds;
            var fin = GameObject.Find("Limites_Fin").GetComponent<Collider>().bounds;
            var raiz = new GameObject("Atmosfera_Suelo").transform;
            var rnd = new System.Random(cultura.Length * 4421 + cultura[0]);
            var matojo = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Integrante4/Art/Generado/Matojo.asset");
            Physics.SyncTransforms();

            Material Plano(string hex, bool dosCaras = false)
            {
                ColorUtility.TryParseHtmlString(hex, out Color c);
                var m = Mat(c);
                m.SetFloat("_Smoothness", cultura == "Archivo" ? 0.25f : 0f);
                if (dosCaras) m.SetFloat("_Cull", 0f);
                return m;
            }
            GameObject Pieza(string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Material m, float giro)
            {
                var go = GameObject.CreatePrimitive(tipo);
                go.name = nombre;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(raiz, false);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giro, 0f));
                go.transform.localScale = escala;
                go.GetComponent<MeshRenderer>().sharedMaterial = m;
                return go;
            }
            void Matojo(Vector3 pos, Material m, float s)
            {
                if (matojo == null) return;
                var go = new GameObject("Det_Matojo", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(raiz, false);
                go.GetComponent<MeshFilter>().sharedMesh = matojo;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rnd.Next(360), 0f));
                go.transform.localScale = new Vector3(s, s * (0.8f + (float)rnd.NextDouble() * 0.6f), s);
            }
            void Rocas(Vector3 pos, Material[] ms, float s)
            {
                int n = rnd.NextDouble() < 0.3 ? 3 : 1;
                for (int i = 0; i < n; i++)
                {
                    float r = s * (0.35f + (float)rnd.NextDouble() * 0.45f) * (i == 0 ? 1f : 0.55f);
                    // planas y ladeadas, medio hundidas: piedras asentadas, no huevos sobre la hierba
                    var roca = Pieza("Det_Roca", PrimitiveType.Sphere, pos + new Vector3(i * r * 0.9f, r * 0.05f, (float)rnd.NextDouble() * r),
                          new Vector3(r * (1.2f + (float)rnd.NextDouble() * 0.5f), r * (0.4f + (float)rnd.NextDouble() * 0.2f), r), ms[rnd.Next(ms.Length)], rnd.Next(360));
                    roca.transform.rotation *= Quaternion.Euler(rnd.Next(-14, 14), 0f, rnd.Next(-14, 14));
                }
            }

            bool conMeseta = amb.meseta > amb.suelo;
            float y = amb.suelo, z0 = Fondo / 2f + 0.6f, z1 = borde + CapaHueco[0] - 0.5f, paso = 2f;
            if (conMeseta) { z0 = borde + 1f; z1 = borde + 36f; paso = 2.6f; }   // en los Andes, el valle de abajo
            // ¿alguna pieza del nivel en esa vertical? Encima (senderos laterales, puestos, muros) o debajo del suelo (el cenote
            // y otros pozos, donde no hay terreno): ahí no se pone nada. Los límites invisibles no cuentan.
            var limites = GameObject.Find("Limites");
            bool Libre(Vector3 p) => !Physics.RaycastAll(p + Vector3.up * 80f, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore)
                .Any(h => limites == null || !h.transform.IsChildOf(limites.transform));

            Material[] rocas, hierbas; Material arbusto, extra = null, extra2 = null;
            switch (cultura)
            {
                case "Mayas":
                    rocas = new[] { Plano("#5C604A"), Plano("#4E5A40"), Plano("#6A6A54") };   // caliza con musgo
                    hierbas = new[] { Plano("#3F7A34", true), Plano("#4E8A3A", true), Plano("#2F6A30", true) };
                    arbusto = Plano("#2E5E2C"); extra = Plano("#C9A030"); break;                         // flores amarillas
                case "Aztecas":
                    rocas = new[] { Plano("#6E5A50") };
                    hierbas = new[] { Plano("#8A9A48", true), Plano("#7A8A3C", true) };                    // tules
                    arbusto = Plano("#4F7F3A"); extra = Plano("#E8A0B8"); extra2 = Plano("#F2EEE6"); break;   // lirios y flores
                case "Incas":
                    rocas = new[] { Plano("#7E7A70"), Plano("#6A665C"), Plano("#8E8A80") };
                    hierbas = new[] { Plano("#B8A860", true), Plano("#A89850", true), Plano("#C8B870", true) };   // ichu de la puna
                    arbusto = Plano("#5E7D40"); break;
                default:
                    rocas = new[] { Plano("#6B2A24"), Plano("#2F4A36"), Plano("#263552"), Plano("#5A3A22"), Plano("#8A6A34") };   // lomos
                    hierbas = new[] { Plano("#E2D6B8", true) };                                                                   // páginas
                    arbusto = Plano("#3B2A1D"); extra = Plano("#E8E0C8"); break;                                                   // velas
            }

            int n = 0;
            for (float x = ini.min.x - 6f; x < fin.max.x + 6f; x += paso)
                foreach (int lado in new[] { 1, -1 })
                    for (int k = 0; k < 2; k++)
                    {
                        var p = new Vector3(x + (float)rnd.NextDouble() * paso, y, lado * (z0 + (float)rnd.NextDouble() * (z1 - z0)));
                        if (p.x > ArenaInicioX && p.x < ArenaFinX && rnd.NextDouble() < 0.5) continue;   // la arena queda más austera
                        if (!Libre(p)) continue;
                        double tirada = rnd.NextDouble();
                        float s = (0.7f + (float)rnd.NextDouble() * 0.9f) * (conMeseta ? 1.7f : 1f);
                        n++;
                        if (cultura == "Aztecas")
                        {
                            p.y = amb.suelo + 0.02f;
                            if (tirada < 0.55)                                                            // hojas de lirio
                            {
                                Pieza("Det_Lirio", PrimitiveType.Cylinder, p, new Vector3(0.9f * s, 0.01f, 0.9f * s), arbusto, rnd.Next(360));
                                if (rnd.NextDouble() < 0.35) Pieza("Det_Flor", PrimitiveType.Sphere, p + Vector3.up * 0.08f, Vector3.one * 0.22f * s, rnd.NextDouble() < 0.6 ? extra : extra2, 0f);
                            }
                            else Matojo(p, hierbas[rnd.Next(hierbas.Length)], s * 1.3f);                  // tules a ras de agua
                        }
                        else if (cultura == "Archivo")
                        {
                            if (tirada < 0.45)                                                            // pila de libros
                            {
                                float alto = 0f; int libros = 2 + rnd.Next(4); float giro = rnd.Next(360);
                                for (int i = 0; i < libros; i++)
                                {
                                    float h = 0.1f + (float)rnd.NextDouble() * 0.06f;
                                    Pieza("Det_Libro", PrimitiveType.Cube, p + Vector3.up * (alto + h / 2f), new Vector3(0.5f + (float)rnd.NextDouble() * 0.3f, h, 0.35f + (float)rnd.NextDouble() * 0.2f),
                                          rocas[rnd.Next(rocas.Length)], giro + rnd.Next(-20, 20));
                                    alto += h;
                                }
                            }
                            else if (tirada < 0.85)                                                       // página suelta
                                Pieza("Det_Pagina", PrimitiveType.Cube, p + Vector3.up * 0.01f, new Vector3(0.3f, 0.005f, 0.42f), hierbas[0], rnd.Next(360));
                            else                                                                          // vela apagada en su plato
                            {
                                Pieza("Det_Plato", PrimitiveType.Cylinder, p + Vector3.up * 0.01f, new Vector3(0.3f, 0.01f, 0.3f), arbusto, 0f);
                                Pieza("Det_Vela", PrimitiveType.Cylinder, p + Vector3.up * 0.14f, new Vector3(0.08f, 0.13f, 0.08f), extra, 0f);
                            }
                        }
                        else if (tirada < 0.5) Matojo(p, hierbas[rnd.Next(hierbas.Length)], s);
                        else if (tirada < 0.88) Rocas(p, rocas, s);
                        else
                        {
                            Pieza("Det_Arbusto", PrimitiveType.Sphere, p + Vector3.up * 0.25f * s, new Vector3(1.3f * s, 0.8f * s, 1.1f * s), arbusto, 0f);
                            if (extra != null && rnd.NextDouble() < 0.5)
                                for (int f = 0; f < 3; f++)
                                    Pieza("Det_Flor", PrimitiveType.Sphere, p + new Vector3(((float)rnd.NextDouble() - 0.5f) * s, 0.55f * s, ((float)rnd.NextDouble() - 0.5f) * s), Vector3.one * 0.15f, extra, 0f);
                        }
                    }
            foreach (var r in raiz.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Debug.Log("Integrante 3: " + n + " detalles en el suelo de " + cultura);
        }

        // Sombra suave bajo cada prop y puerta de cultura (como ContactShadows del Integrante 4, con su sprite Sombra), para
        // que se asienten en el suelo en vez de parecer flotar.
        static void SombrasContacto()
        {
            var sombra = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Integrante4/Art/Generado/Sombra.png");
            var nivel = GameObject.Find("Nivel");
            if (sombra == null || nivel == null) return;
            var raiz = new GameObject("Atmosfera_Sombras").transform;
            foreach (Transform t in nivel.transform)
            {
                if (!t.name.StartsWith("Kit_Prop_") && !t.name.StartsWith("Kit_Puerta")) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var go = new GameObject("Sombra_" + t.name);
                go.transform.SetParent(raiz, false);
                go.transform.SetPositionAndRotation(new Vector3(b.center.x, b.min.y + 0.04f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
                go.transform.localScale = new Vector3(Mathf.Max(0.8f, b.size.x * 1.3f), Mathf.Max(0.8f, b.size.z * 1.3f), 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sombra; sr.sortingOrder = -5;
            }
        }

        // Minimapa del Integrante 4 (vista desde arriba en los niveles 3D): usa la imagen que ya horneó él
        // (Integrante4/Art/Minimap/Minimapa_NivelN.png) con el mismo rectángulo que su BakeMinimap: del inicio - 12 m al
        // portal + 12 m, ±32 m de fondo, a 10 px por metro. No se vuelve a hornear para no tocar su carpeta.
        static void Minimapa(int nivel)
        {
            var mapa = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Integrante4/Art/Minimap/Minimapa_Nivel" + nivel + ".png");
            if (mapa == null) { Debug.LogWarning("Integrante 3: falta la imagen del minimapa del nivel " + nivel + " (Integrante 4)"); return; }
            const float margen = 12f, pxPorMetro = 10f, medioFondo = 32f;
            float x0 = GameObject.Find("PlayerStart").transform.position.x - margen, x1 = GameObject.Find("PortalLlegada").transform.position.x + margen;
            float v0 = -medioFondo, v1 = medioFondo;
            x1 = x0 + Mathf.RoundToInt((x1 - x0) * pxPorMetro) / pxPorMetro;
            v1 = v0 + Mathf.RoundToInt((v1 - v0) * pxPorMetro) / pxPorMetro;
            var fuente = new GameObject("MinimapaFuente").AddComponent<MinimapSource>();
            fuente.map = mapa;
            fuente.worldMin = new Vector2(x0, v0);
            fuente.worldMax = new Vector2(x1, v1);
            fuente.topView = true;
            fuente.level = nivel;
        }

        // Seis cajas sólidas invisibles alrededor de todo el nivel y una zona de caída bajo la superficie más baja.
        const float Techo = 12f, Grosor = 2f, Hueco = 6f;

        static void Limites(Transform inicio)
        {
            Physics.SyncTransforms();
            var raiz = GameObject.Find("Nivel").transform;
            Bounds b = default; bool hay = false; float techo = float.MinValue;
            foreach (var c in raiz.GetComponentsInChildren<Collider>())
            {
                if (!hay) { b = c.bounds; hay = true; } else b.Encapsulate(c.bounds);
                if (!c.isTrigger && c.gameObject.layer == Capa("Entorno")) techo = Mathf.Max(techo, c.bounds.max.y);
            }
            float zMedio = Mathf.Max(-b.min.z, b.max.z) + 1f, x0 = b.min.x, x1 = b.max.x, arriba = techo + Techo, suelo = b.min.y - Hueco, t = Grosor;
            var padre = new GameObject("Limites").transform;
            Caja(padre, "Inicio", new Vector3(x0 - t, suelo - t, -zMedio - t), new Vector3(x0, arriba + t, zMedio + t));
            Caja(padre, "Fin", new Vector3(x1, suelo - t, -zMedio - t), new Vector3(x1 + t, arriba + t, zMedio + t));
            Caja(padre, "Izquierda", new Vector3(x0 - t, suelo - t, -zMedio - t), new Vector3(x1 + t, arriba + t, -zMedio));
            Caja(padre, "Derecha", new Vector3(x0 - t, suelo - t, zMedio), new Vector3(x1 + t, arriba + t, zMedio + t));
            Caja(padre, "Techo", new Vector3(x0 - t, arriba, -zMedio - t), new Vector3(x1 + t, arriba + t, zMedio + t));
            Caja(padre, "Suelo", new Vector3(x0 - t, suelo - t, -zMedio - t), new Vector3(x1 + t, suelo, zMedio + t));

            var zona = new GameObject("ZonaCaida");
            zona.transform.SetParent(padre, false);
            Vector3 a = new Vector3(x0, suelo, -zMedio), z = new Vector3(x1, b.min.y - 0.5f, zMedio);
            zona.transform.position = (a + z) / 2f;
            var trig = zona.AddComponent<BoxCollider>();
            trig.size = z - a;
            trig.isTrigger = true;
            var caida = zona.AddComponent<ZonaCaida>();
            caida.inicio = inicio;
            caida.puntosControl = GameObject.FindGameObjectsWithTag("Checkpoint").Select(c => c.transform).OrderBy(c => c.position.x).ToArray();
        }

        static void Caja(Transform padre, string nombre, Vector3 min, Vector3 max)
        {
            var go = new GameObject("Limites_" + nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = (min + max) / 2f;
            go.layer = CapaIgnoreRaycast;   // frena al robot, pero no a la cámara 3D: un muro invisible no debe acercarla a él
            go.AddComponent<BoxCollider>().size = max - min;
        }

        const int CapaIgnoreRaycast = 2;
        // Piezas de la caverna de Camazotz que se aclaran cuando tapan al robot (TransparenciaCamara) en vez de acercar la cámara.
        static readonly string[] Transparentables = { "Muro_Caverna_", "Muro_Frente_Caverna_", "Techo_Caverna", "Estalactita_", "Estalagmita_" };

        // Los muros de la caverna pasan a la capa que la cámara ignora (siguen frenando al robot) y se vuelven translúcidos
        // al tapar al robot. Cada material opaco tiene un gemelo transparente guardado como asset.
        static void ParedesTransparentes()
        {
            var nivel = GameObject.Find("Nivel");
            if (nivel == null) return;
            bool Es(string n) => Transparentables.Any(p => n.StartsWith(p) || n.StartsWith("Kit_" + p));
            var piezas = new System.Collections.Generic.List<TransparenciaCamara.Pieza>();
            var gemelos = new System.Collections.Generic.Dictionary<Material, Material>();
            foreach (var t in nivel.GetComponentsInChildren<Transform>(true))
            {
                if (!Es(t.name)) continue;
                if (t.GetComponent<Collider>() != null) t.gameObject.layer = CapaIgnoreRaycast;
                var r = t.GetComponent<Renderer>();
                if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                var opacos = r.sharedMaterials;
                piezas.Add(new TransparenciaCamara.Pieza { render = r, opacos = opacos, transparentes = opacos.Select(m => Gemelo(m, gemelos)).ToArray() });
            }
            if (piezas.Count == 0) return;
            var tc = new GameObject("TransparenciaCamara").AddComponent<TransparenciaCamara>();
            tc.piezas = piezas.ToArray();
        }

        static Material Gemelo(Material opaco, System.Collections.Generic.Dictionary<Material, Material> hechos)
        {
            if (opaco == null) return null;
            if (hechos.TryGetValue(opaco, out var hecho)) return hecho;
            const string carpeta = "Assets/Integrante3/Niveles/Materiales/Transparentes";
            if (!AssetDatabase.IsValidFolder("Assets/Integrante3/Niveles/Materiales")) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles", "Materiales");
            if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles/Materiales", "Transparentes");
            string nombre = AssetDatabase.Contains(opaco) ? opaco.name : "Bloque_" + ColorUtility.ToHtmlStringRGB(opaco.color);
            string ruta = carpeta + "/" + nombre + "_T.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(opaco); AssetDatabase.CreateAsset(m, ruta); }
            else m.CopyPropertiesFromMaterial(opaco);
            m.SetFloat("_Surface", 1f);                                   // transparente, mezcla alfa
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            hechos[opaco] = m;
            return m;
        }

        // ======================= Arte: kits de Blender (skill unit404-niveles-blender) =======================
        // Mismo patrón que LevelSceneBuilder.ApplyKit del Integrante 4: cada bloque gris se viste con la pieza del kit de su
        // cultura según su nombre; el bloque queda como collider y se apaga su renderer. Los kits salen de
        // Assets/Integrante3/Art/Herramientas~/kits_integrante3.py.

        const string Arte = "Assets/Integrante3/Art/";

        // Piezas con forma o color propios (árboles, chinampas, libro, adoratorios...) que se quedan como están.
        static readonly string[] SinKit = { "Tronco_", "Copa_", "Chinampa_", "Cenote_", "Puesto_", "Libro_", "Atril", "Adoratorio_", "Puente_", "Charco", "Estela_", "Estalagmita_" };

        public static string PiezaDelKit(string bloque, Vector3 tam)
        {
            if (bloque.StartsWith("Columna_")) return "column";
            if (bloque.StartsWith("Terraza")) return "stairs";
            if (bloque.StartsWith("Bloque") || bloque.StartsWith("Escalinata")) return "block";
            if (bloque.StartsWith("Torre_")) return "tower";
            if (bloque.StartsWith("Muro") || bloque.StartsWith("Estanteria_")) return "wall";
            return tam.y > 2.5f ? "block" : "platform";       // las masas altas se rellenan con bloques, no se estira una losa
        }

        static Vector3 TamNominal(string pieza)
        {
            switch (pieza)
            {
                case "column": return new Vector3(1.4f, 6f, 1.4f);
                case "wall": return new Vector3(10f, 5f, 1f);
                case "tower": return new Vector3(5.6f, 8f, 5.6f);
                case "stairs": return new Vector3(6f, 2f, 2f);
                case "block": return new Vector3(3f, 3f, 2f);
                default: return new Vector3(4f, 1f, 4f);
            }
        }

        static void Vestir(string cultura)
        {
            string prefijo = cultura.ToLowerInvariant(), carpeta = Arte + cultura + "/";
            if (!AssetDatabase.IsValidFolder(Arte + cultura)) { Debug.LogWarning("Integrante 3: sin kit de " + cultura + ", el nivel queda en bloques grises"); return; }
            int entorno = Capa("Entorno");
            var bloques = new System.Collections.Generic.List<Transform>();
            foreach (var r in GameObject.Find("Nivel").GetComponentsInChildren<MeshRenderer>())
            {
                var go = r.gameObject;
                if (!r.enabled || go.tag != "Untagged" || go.layer != entorno || go.GetComponent<BoxCollider>() == null) continue;
                if (go.name.StartsWith("Kit_") || SinKit.Any(p => go.name.StartsWith(p))) continue;
                if (go.GetComponentInParent<ObstaculoMovil>() != null || go.GetComponentInParent<ObstaculoPendulo>() != null) continue;
                bloques.Add(go.transform);
            }
            foreach (var b in bloques)
            {
                string prop = PropDe(b.name);
                if (prop != null)
                {
                    // un prop entero llena su bloque (base en el suelo del bloque), sin mosaico
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + prefijo + "_" + prop + ".fbx");
                    if (pf == null) { Debug.LogWarning("Integrante 3: falta el prop " + prefijo + "_" + prop); continue; }
                    Vector3 pt = PropTam[prop], s = b.localScale;
                    var kp = Colocar(pf, b, MaterialKit(cultura, prefijo + "_" + prop), new Vector3(s.x / pt.x, s.y / pt.y, s.z / pt.z),
                                     b.position + b.rotation * (Vector3.down * s.y / 2f));
                    AjustarBajoCollider(kp, b);
                    b.GetComponent<MeshRenderer>().enabled = false;
                    continue;
                }
                Vector3 tam = b.localScale;
                string pieza = PiezaDelKit(b.name, tam);
                bool arena = pieza == "platform" && b.position.x > ArenaInicioX && b.position.x < ArenaFinX;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + prefijo + "_" + pieza + ".fbx");
                if (prefab == null) { Debug.LogWarning("Integrante 3: falta la pieza " + prefijo + "_" + pieza); continue; }
                var mat = MaterialKit(cultura, arena ? prefijo + "_arena_platform" : prefijo + "_" + pieza);
                Vector3 nom = TamNominal(pieza);
                Vector3 mod = pieza == "block" && tam.x > 12f ? nom * 2f : nom;   // masas grandes: sillares del doble, sin cuadrícula de paneles
                int nx = 1, ny = 1, nz = 1;
                if (pieza == "platform") { nx = Mathf.Max(1, Mathf.RoundToInt(tam.x / mod.x)); nz = Mathf.Max(1, Mathf.RoundToInt(tam.z / mod.z)); }
                else if (pieza == "block") { nx = Mathf.Max(1, Mathf.RoundToInt(tam.x / mod.x)); ny = Mathf.Max(1, Mathf.RoundToInt(tam.y / mod.y)); nz = Mathf.Max(1, Mathf.RoundToInt(tam.z / mod.z)); }
                else if (pieza == "wall") nx = Mathf.Max(1, Mathf.RoundToInt(tam.x / mod.x));
                var escala = new Vector3(tam.x / (nx * nom.x), tam.y / (ny * nom.y), tam.z / (nz * nom.z));
                for (int ix = 0; ix < nx; ix++)
                    for (int iy = 0; iy < ny; iy++)
                        for (int iz = 0; iz < nz; iz++)
                        {
                            var local = new Vector3((ix + 0.5f) / nx - 0.5f, -0.5f + iy / (float)ny, (iz + 0.5f) / nz - 0.5f);
                            var kit = Colocar(prefab, b, mat, escala, b.position + b.rotation * Vector3.Scale(local, tam));
                            if (pieza != "platform" && iy == ny - 1) AjustarBajoCollider(kit, b);
                        }
                b.GetComponent<MeshRenderer>().enabled = false;
            }
        }

        static GameObject Colocar(GameObject prefab, Transform bloque, Material mat, Vector3 escala, Vector3 pos)
        {
            var kit = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bloque.parent);
            kit.name = "Kit_" + bloque.name;
            kit.transform.rotation = bloque.rotation;
            kit.transform.localScale = escala;
            kit.transform.position = pos;
            foreach (var t in kit.GetComponentsInChildren<Transform>()) t.gameObject.layer = bloque.gameObject.layer;
            foreach (var kr in kit.GetComponentsInChildren<Renderer>())
            {
                var mats = kr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                kr.sharedMaterials = mats;
            }
            return kit;
        }

        // El arte nunca sobresale del collider: si lo hiciera, el jugador se hundiría en almenas y remates.
        static void AjustarBajoCollider(GameObject kit, Transform bloque)
        {
            var caja = bloque.GetComponent<BoxCollider>();
            var rs = kit.GetComponentsInChildren<Renderer>();
            if (caja == null || rs.Length == 0) return;
            Bounds vis = rs[0].bounds; foreach (var r in rs) vis.Encapsulate(r.bounds);
            float tope = caja.bounds.max.y, base0 = kit.transform.position.y;
            if (vis.max.y <= tope + 0.01f || vis.max.y - base0 < 0.01f) return;
            Vector3 s = kit.transform.localScale;
            s.y *= (tope - base0) / (vis.max.y - base0);
            kit.transform.localScale = s;
        }

        // ======================= Arte: elementos de juego (elements.py de la skill) =======================
        // Como ApplyElements del Integrante 4: la primitiva conserva su collider, tag y comportamiento, y el modelo de su
        // cultura va de hijo llenando la misma caja (localScale = unidad de la primitiva / tamaño modelado), así se mueve
        // con los obstáculos y se oculta con los recolectables. Salen de Art/Herramientas~/elementos_integrante3.py.

        public static string ArteElemento(GameObject go)
        {
            switch (go.tag)
            {
                case "Fragmento": return "crystal";
                case "Propulsor": return "ring";
                case "Glifo": return "tablet";
                case "Checkpoint": return "checkpoint";
            }
            string n = go.name;
            if (n.StartsWith("AroVisual_")) return "ring";
            if (n.StartsWith("Pelota_")) return "ball";
            if (n.StartsWith("Estalactita_") || n.StartsWith("Estalagmita_")) return "stalactite";
            if (n.StartsWith("Liana_")) return "vine";
            if (n.StartsWith("Estela_")) return "stela";
            if (n.StartsWith("Canoa_")) return "canoe";
            if (n.StartsWith("Puesto_")) return "stall";
            if (n.StartsWith("Roca_")) return "boulder";
            if (n.StartsWith("Puente_Tablon_")) return "plank";
            if (n.StartsWith("Pagina_Voladora_")) return "page";
            if (n.StartsWith("Estanteria_Movil_")) return "bookcase";
            if (n.StartsWith("Atril_")) return "lectern";
            if (n.StartsWith("Chinampa_")) return "chinampa";
            if (n.StartsWith("Tronco_")) return "ceiba";
            if (n.StartsWith("Copa_")) return "copa";
            if (n.StartsWith("Adoratorio_Tlaloc")) return "tlaloc";
            if (n.StartsWith("Adoratorio_Huitzilopochtli")) return "huitzilopochtli";
            return null;
        }

        // Tamaño al que se modeló cada elemento (ejes de Unity): igual que NOMINAL en elements.py y elementos_integrante3.py.
        public static Vector3 TamElemento(string arte)
        {
            switch (arte)
            {
                case "crystal": return new Vector3(0.6f, 0.6f, 0.6f);
                case "ring": return new Vector3(2.5f, 0.3f, 2.5f);
                case "tablet": return new Vector3(0.7f, 1f, 0.2f);
                case "checkpoint": return new Vector3(1f, 4f, 1f);
                case "ball": return new Vector3(1.2f, 1.2f, 1.2f);
                case "stalactite": return new Vector3(0.8f, 3f, 0.8f);
                case "vine": return new Vector3(0.4f, 6f, 0.4f);
                case "stela": return new Vector3(1f, 3f, 1f);
                case "canoe": return new Vector3(1.2f, 0.6f, 3.5f);
                case "stall": return new Vector3(3f, 1.5f, 2.5f);
                case "boulder": return new Vector3(1.4f, 1.4f, 1.4f);
                case "plank": return new Vector3(7.6f, 0.4f, 3f);
                case "page": return new Vector3(1f, 1.4f, 0.05f);
                case "bookcase": return new Vector3(1.5f, 7f, 3f);
                case "lectern": return new Vector3(2f, 1.5f, 2f);
                case "chinampa": return new Vector3(5f, 1.2f, 7f);
                case "ceiba": return new Vector3(1f, 6f, 1f);
                case "copa": return new Vector3(4f, 0.8f, 4f);
                case "tlaloc": case "huitzilopochtli": return new Vector3(3f, 4f, 2f);
                default: return Vector3.one;
            }
        }

        static void Elementos(string cultura)
        {
            string prefijo = cultura.ToLowerInvariant(), carpeta = Arte + cultura + "/";
            if (!AssetDatabase.IsValidFolder(Arte + cultura)) return;
            var objetivos = GameObject.Find("Nivel").GetComponentsInChildren<MeshRenderer>()
                .Select(r => r.gameObject).Where(g => !g.name.StartsWith("Kit_") && ArteElemento(g) != null).ToArray();
            foreach (var go in objetivos)
            {
                string arte = ArteElemento(go);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + prefijo + "_" + arte + ".fbx");
                if (prefab == null) { Debug.LogWarning("Integrante 3: falta el elemento " + prefijo + "_" + arte); continue; }
                var mat = MaterialKit(cultura, prefijo + "_" + arte);
                Vector3 unidad = go.GetComponent<MeshFilter>().sharedMesh.name == "Cylinder" ? new Vector3(1f, 2f, 1f) : Vector3.one, tam = TamElemento(arte);
                Vector3 s = go.transform.localScale;
                if (arte == "checkpoint" && s.z > 2f * tam.z)
                {
                    // Puerta de punto de control que cruza todo el camino: dos terminales sin estirar, una a cada lado.
                    // tamaño real del modelo (ancho y fondo sin estirar, alto = el de la puerta): mundo = s * escala * tam
                    foreach (int lado in new[] { -1, 1 })
                    {
                        var t = Elemento(prefab, go, mat, "Kit_" + go.name + (lado < 0 ? "_I" : "_D"));
                        t.transform.localPosition = new Vector3(0f, 0f, lado * (0.5f - tam.z * 0.5f / s.z));
                        t.transform.localScale = new Vector3(1f / s.x, 1f / tam.y, 1f / s.z);
                    }
                }
                else
                {
                    var k = Elemento(prefab, go, mat, "Kit_" + go.name);
                    k.transform.localScale = new Vector3(unidad.x / tam.x, unidad.y / tam.y, unidad.z / tam.z);
                }
                go.GetComponent<MeshRenderer>().enabled = false;
            }

            // Arco del portal sobre la plataforma de llegada: solo decoración, cruza el camino (Z, mundos 3D).
            var pad = GameObject.Find("PortalLlegada");
            var arco = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + prefijo + "_arch.fbx");
            if (pad == null || arco == null) { Debug.LogWarning("Integrante 3: falta el arco " + prefijo + "_arch"); return; }
            var a = (GameObject)PrefabUtility.InstantiatePrefab(arco, pad.transform.parent);
            a.name = "PortalArco";
            a.transform.position = pad.transform.position - Vector3.up * pad.transform.localScale.y / 2f;
            a.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Pintar(a, 0, MaterialKit(cultura, prefijo + "_arch"));

            // La plataforma de llegada se viste con la losa de la arena (grietas del acento) y el faro brilla en el acento.
            var losa = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + prefijo + "_platform.fbx");
            if (losa != null)
            {
                Vector3 t = pad.transform.localScale, nom = TamNominal("platform");
                Colocar(losa, pad.transform, MaterialKit(cultura, prefijo + "_arena_platform"), new Vector3(t.x / nom.x, t.y / nom.y, t.z / nom.z),
                        pad.transform.position - Vector3.up * t.y / 2f);
                pad.GetComponent<MeshRenderer>().enabled = false;
            }
            var faro = GameObject.Find("PortalFaro");
            if (faro != null && Acentos.TryGetValue(cultura, out string hex) && ColorUtility.TryParseHtmlString(hex, out Color acento))
            {
                var m = Mat(acento);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", acento * 2.5f);
                faro.GetComponent<Renderer>().sharedMaterial = m;
                faro.transform.localScale = new Vector3(0.25f, faro.transform.localScale.y, 0.25f);
            }
        }

        // Acento emisivo de cada cultura (el mismo de PALETTE en kits_integrante3.py).
        static readonly System.Collections.Generic.Dictionary<string, string> Acentos = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Mayas", "#33D17A" }, { "Aztecas", "#21C7E0" }, { "Incas", "#FFC233" }, { "Archivo", "#9B7BFF" },
        };

        static GameObject Elemento(GameObject prefab, GameObject padre, Material mat, string nombre)
        {
            var kit = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre.transform);
            kit.name = nombre;
            kit.transform.localPosition = Vector3.zero;
            kit.transform.localRotation = Quaternion.identity;
            Pintar(kit, padre.layer, mat);
            return kit;
        }

        static void Pintar(GameObject kit, int capa, Material mat)
        {
            foreach (var t in kit.GetComponentsInChildren<Transform>()) t.gameObject.layer = capa;
            foreach (var kr in kit.GetComponentsInChildren<Renderer>())
            {
                var mats = kr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                kr.sharedMaterials = mats;
            }
        }

        // ======================= Arte: props de cultura (props.py de la skill) =======================
        // Como Prop/Gate del Integrante 4 en sus niveles 3D: bloques sólidos al borde del camino y puertas (dos pilares y un
        // dintel) que Vestir viste con el prop de su cultura; el bloque queda como collider. Se colocan solos: se busca el
        // suelo bajo cada sitio candidato y se descarta si el prop no queda entero sobre él o si taparía algo (recolectables,
        // enemigos, obstáculos, zonas de viento o de humo). Salen de Art/Herramientas~/props_integrante3.py.

        // Tamaño de cada prop (ancho, alto, fondo): igual que NOMINAL en props_integrante3.py.
        public static readonly System.Collections.Generic.Dictionary<string, Vector3> PropTam = new System.Collections.Generic.Dictionary<string, Vector3>
        {
            { "incensario", new Vector3(1f, 1.5f, 1f) }, { "altarmaya", new Vector3(1.8f, 1f, 1.8f) }, { "jaguar", new Vector3(1.2f, 1.55f, 2.3f) },
            { "vasijas", new Vector3(1.6f, 1.2f, 1.4f) }, { "serpiente", new Vector3(1.4f, 4.5f, 1.6f) }, { "dintelmaya", new Vector3(8.4f, 1.4f, 1.4f) },
            { "chacmool", new Vector3(1.1f, 1.2f, 2f) }, { "brasero", new Vector3(1.2f, 1.6f, 1.2f) }, { "piedrasol", new Vector3(2.6f, 2.9f, 0.7f) },
            { "maguey", new Vector3(2f, 1.2f, 2f) }, { "cabezaserpiente", new Vector3(1.4f, 1.4f, 2f) }, { "aguila", new Vector3(1.2f, 3.4f, 1.2f) },
            { "dintelazteca", new Vector3(8.4f, 1.4f, 1.4f) },
            { "intihuatana", new Vector3(1.8f, 2.2f, 1.8f) }, { "qolqa", new Vector3(2.4f, 3f, 2.4f) }, { "aribalos", new Vector3(1.4f, 1.4f, 1.2f) },
            { "braseroinca", new Vector3(1f, 1.4f, 1f) }, { "llama", new Vector3(0.6f, 2.05f, 1.4f) }, { "jambainca", new Vector3(1.4f, 4f, 1.4f) },
            { "dintelinca", new Vector3(8.4f, 1.2f, 1.4f) },
            { "pilalibros", new Vector3(1.4f, 1.6f, 1.2f) }, { "tintero", new Vector3(1f, 1.7f, 1f) }, { "candelabro", new Vector3(0.8f, 2.2f, 0.8f) },
            { "globo", new Vector3(1f, 2f, 1f) }, { "baul", new Vector3(1.65f, 1.4f, 1f) }, { "columnalibros", new Vector3(1.3f, 4.6f, 1.3f) },
            { "dintellibro", new Vector3(9f, 1.4f, 1.6f) },
        };

        struct Decoracion { public string[] borde; public string pilar, dintel, fuego; }
        static readonly System.Collections.Generic.Dictionary<string, Decoracion> Decoraciones = new System.Collections.Generic.Dictionary<string, Decoracion>
        {
            { "Mayas", new Decoracion { borde = new[] { "incensario", "altarmaya", "jaguar", "vasijas" }, pilar = "serpiente", dintel = "dintelmaya", fuego = "incensario" } },
            { "Aztecas", new Decoracion { borde = new[] { "chacmool", "brasero", "piedrasol", "maguey", "cabezaserpiente" }, pilar = "aguila", dintel = "dintelazteca", fuego = "brasero" } },
            { "Incas", new Decoracion { borde = new[] { "intihuatana", "qolqa", "aribalos", "braseroinca", "llama" }, pilar = "jambainca", dintel = "dintelinca", fuego = "braseroinca" } },
            { "Archivo", new Decoracion { borde = new[] { "pilalibros", "tintero", "candelabro", "globo", "baul" }, pilar = "columnalibros", dintel = "dintellibro", fuego = "candelabro" } },
        };

        static readonly float[] PuertasX = { 12f, 41f, 60f, 81f, 112f, 164f };
        static int numProp;

        /// <summary>Prop que viste un bloque por su nombre ("Prop_3_jaguar", "Puerta2_I_serpiente"), o null.</summary>
        public static string PropDe(string bloque)
        {
            if (!bloque.StartsWith("Prop_") && !bloque.StartsWith("Puerta")) return null;
            string k = bloque.Substring(bloque.LastIndexOf('_') + 1);
            return PropTam.ContainsKey(k) ? k : null;
        }

        static void Props(string cultura)
        {
            if (!Decoraciones.TryGetValue(cultura, out Decoracion dec)) return;
            string prefijo = cultura.ToLowerInvariant();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Arte + cultura + "/" + prefijo + "_" + dec.borde[0] + ".fbx") == null) return;
            Physics.SyncTransforms();
            var r = GameObject.Find("Nivel").transform;
            var inicio = GameObject.Find("PlayerStart").transform.position;
            var portal = GameObject.Find("PortalLlegada").transform.position;
            var rnd = new System.Random(cultura.Sum(ch => (int)ch) * 7919);   // estable entre ejecuciones
            numProp = 0;

            // Puertas: un pilar a cada borde del camino y el dintel encima.
            int nPuerta = 0;
            Vector3 ps = PropTam[dec.pilar], ls = PropTam[dec.dintel];
            float zp = Fondo / 2f - ps.z / 2f - 0.05f;
            foreach (float x in PuertasX)
            {
                if (x > ArenaInicioX - 4f && x < ArenaFinX + 2f) continue;
                if (!CabeProp(x, zp, ps, out float suelo1) || !CabeProp(x, -zp, ps, out float suelo2) || Mathf.Abs(suelo1 - suelo2) > 0.05f) continue;
                Vector3 centroDintel = new Vector3(x, suelo1 + ps.y + ls.y / 2f, 0f);
                if (Physics.CheckBox(centroDintel, new Vector3(ls.z, ls.y, ls.x) * 0.49f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) continue;
                nPuerta++;
                foreach (int lado in new[] { -1, 1 })
                {
                    var p = Solido(r, "Puerta" + nPuerta + "_" + (lado < 0 ? "I" : "D") + "_" + dec.pilar, x, suelo1 + ps.y / 2f, ps.x, ps.y, Muro, lado * zp, ps.z);
                    if (lado < 0) p.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
                var d = Solido(r, "Puerta" + nPuerta + "_Dintel_" + dec.dintel, x, centroDintel.y, ls.x, ls.y, Muro, 0f, ls.z);
                d.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // cruza el camino
                Physics.SyncTransforms();
            }

            // Props al borde del camino, alternando lados; en la arena solo el fuego de las esquinas.
            int lado2 = 1;
            for (float x = 6f; x < portal.x - 4f; x += 6.5f)
            {
                lado2 = -lado2;
                if (x > ArenaInicioX - 3f && x < ArenaFinX + 1f) continue;
                if (Mathf.Abs(x - inicio.x) < 5f) continue;
                string tipo = dec.borde[rnd.Next(dec.borde.Length)];
                PonerProp(r, tipo, x + (float)rnd.NextDouble() * 2f - 1f, lado2);
            }
            foreach (float x in new[] { ArenaInicioX + 2f, ArenaFinX - 2f })
                foreach (int lado in new[] { -1, 1 }) PonerProp(r, dec.fuego, x, lado, ArenaFondo - 2.5f);
        }

        static void PonerProp(Transform r, string tipo, float x, int lado, float ancho = Fondo)
        {
            Vector3 t = PropTam[tipo];
            float z = lado * (ancho / 2f - t.z / 2f - 0.1f);
            if (!CabeProp(x, z, t, out float suelo)) return;
            var go = Solido(r, "Prop_" + (++numProp) + "_" + tipo, x, suelo + t.y / 2f, t.x, t.y, Muro, z, t.z);
            if (lado < 0) go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // los dos lados miran al camino
            Physics.SyncTransforms();
        }

        // ¿Cabe un prop de tamaño t con su centro en (x, z)? Busca el suelo: una superficie grande del recorrido (no una copa,
        // un muro ni una pieza móvil) bajo toda su huella, y el hueco encima libre de cualquier otro collider.
        static bool CabeProp(float x, float z, Vector3 t, out float suelo)
        {
            suelo = 0f;
            Collider base0 = null;
            foreach (var esquina in new[] { new Vector2(0f, 0f), new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
            {
                var o = new Vector3(x + esquina.x * t.x * 0.45f, 60f, z + esquina.y * t.z * 0.45f);
                // el primer suelo de arriba abajo, atravesando techos, copas y límites (lo que quede encima lo descarta CheckBox)
                var hits = Physics.RaycastAll(o, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Where(h => EsSuelo(h.collider)).ToArray();
                if (hits.Length == 0) return false;
                var hit = hits[0];
                var c = hit.collider;
                if (base0 == null) { base0 = c; suelo = hit.point.y; }
                else if (Mathf.Abs(hit.point.y - suelo) > 0.05f) return false;
            }
            var centro = new Vector3(x, suelo + t.y / 2f + 0.03f, z);
            return !Physics.CheckBox(centro, t * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        }

        static bool EsSuelo(Collider c)
        {
            var go = c.gameObject;
            if (go.tag != "Untagged" || go.layer != Capa("Entorno") || !(c is BoxCollider)) return false;
            if (go.GetComponentInParent<ObstaculoMovil>() != null || go.GetComponentInParent<ObstaculoPendulo>() != null) return false;
            string n = go.name;
            if (n.StartsWith("Limites") || n.StartsWith("Prop_") || n.StartsWith("Puerta") || n.StartsWith("Muro") || n.StartsWith("Techo") ||
                n.StartsWith("Copa") || n.StartsWith("Tronco") || n.StartsWith("Estanteria") || n.StartsWith("Estela")) return false;
            var b = c.bounds;
            return b.size.x >= 6f && b.size.z >= 6f;
        }

        // ======================= Arte: paisaje de fondo (backdrops.py de la skill) =======================
        // Como Backdrop/Terrain/CultureDayLook del Integrante 4: tres capas de paisaje (cerca, media, lejos) repetidas a lo
        // largo del nivel a los dos lados del camino 3D, terreno fuera del camino, cielo degradado y bruma de la cultura.
        // Solo se aplica a las culturas que ya tienen paisaje (Art/Herramientas~/fondos_integrante3.py).

        struct Ambiente
        {
            public float suelo;                 // altura del terreno y de la base de las capas
            public string terreno;
            public Color cielo, bruma;
            public float liso, densidad;        // suavidad del terreno, densidad de la bruma (0 = 0.0055)
            public Color luz;                   // luz ambiente (negro = bruma * 0.6)
            public float meseta;                // > suelo: el camino va sobre una meseta de roca con su borde a esta altura
            public string roca, hierba;         // colores de la meseta
            public Vector2[] abismos;           // tramos en X sin meseta (el abismo bajo el puente)
        }
        static readonly System.Collections.Generic.Dictionary<string, Ambiente> Ambientes = new System.Collections.Generic.Dictionary<string, Ambiente>
        {
            // selva húmeda: bruma verdosa, terreno de selva
            { "Mayas", new Ambiente { suelo = -1f, terreno = "#355E2E", cielo = new Color(0.30f, 0.52f, 0.70f), bruma = new Color(0.74f, 0.82f, 0.74f), liso = 0f, meseta = float.NegativeInfinity } },
            // lago de Texcoco: el terreno es el propio lago, a la altura del Lago del nivel
            { "Aztecas", new Ambiente { suelo = -3f, terreno = "#3F7F96", cielo = new Color(0.24f, 0.47f, 0.80f), bruma = new Color(0.80f, 0.85f, 0.90f), liso = 0.6f, meseta = float.NegativeInfinity } },
            // Machu Picchu: el camino va por la cresta, sobre una meseta de roca; el valle del Urubamba queda 30 m abajo
            { "Incas", new Ambiente { suelo = -30f, terreno = "#5A7A3C", cielo = new Color(0.28f, 0.50f, 0.82f), bruma = new Color(0.84f, 0.88f, 0.94f), densidad = 0.0035f,
                                      meseta = -0.02f, roca = "#76735F", hierba = "#668A42", abismos = new[] { new Vector2(80.5f, 119.5f) } } },
            // el Archivo no tiene cielo; su suelo queda un poco por debajo del camino (que se vea dónde no se pisa): suelo pulido oscuro y bruma violeta que se traga las estanterías
            { "Archivo", new Ambiente { suelo = -0.6f, terreno = "#140F16", cielo = new Color(0.03f, 0.02f, 0.05f), bruma = new Color(0.10f, 0.08f, 0.14f), liso = 0.2f,
                                        densidad = 0.010f, luz = new Color(0.24f, 0.21f, 0.30f), meseta = float.NegativeInfinity } },
        };

        static readonly string[] Capas = { "near", "mid", "far" };
        static readonly float[] CapaHueco = { 6.5f, 18f, 42f }, CapaBaja = { 0f, 0.4f, 0.9f }, CapaEscala = { 1f, 1.6f, 2.6f };
        const float ArchivoMidBaja = 6f;
        public const float TiraPaisaje = 60f;   // largo de cada tira en backdrops.py

        static void Paisaje(string cultura)
        {
            string prefijo = cultura.ToLowerInvariant(), carpeta = Arte + cultura + "/";
            if (!Ambientes.TryGetValue(cultura, out Ambiente amb) || AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + prefijo + "_bg_near.fbx") == null) return;
            var raiz = new GameObject("Paisaje").transform;
            float borde = GameObject.Find("Limites_Derecha").GetComponent<Collider>().bounds.min.z;
            var ini = GameObject.Find("Limites_Inicio").GetComponent<Collider>().bounds;
            var fin = GameObject.Find("Limites_Fin").GetComponent<Collider>().bounds;
            float x0 = ini.max.x - 30f, x1 = fin.min.x + 30f;

            foreach (int lado in new[] { 1, -1 })
                for (int i = 0; i < Capas.Length; i++)
                {
                    string malla = prefijo + "_bg_" + Capas[i];
                    if (cultura == "Archivo" && Capas[i] == "far") continue;   // su capa lejana son los Ecos de las siete culturas
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + malla + ".fbx");
                    if (prefab == null) { Debug.LogWarning("Integrante 3: falta el paisaje " + malla); continue; }
                    var mat = MaterialKit(cultura, malla);
                    float s = CapaEscala[i], tira = TiraPaisaje * s, z = lado * (borde + CapaHueco[i]);
                    int k = 0;
                    for (float x = x0 + tira / 2f; x - tira / 2f < x1; x += tira)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, raiz);
                        go.name = "Paisaje_" + Capas[i] + "_" + (lado > 0 ? "D" : "I") + "_" + (++k);
                        go.transform.localScale = Vector3.one * s;
                        // en el Archivo la segunda fila de estanterías se hunde un poco: deja ver los Ecos que flotan detrás
                        float baja = CapaBaja[i] + (cultura == "Archivo" && Capas[i] == "mid" ? ArchivoMidBaja : 0f);
                        go.transform.position = new Vector3(x, amb.suelo - baja, z);
                        go.transform.rotation = lado > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                        // el borde delantero de la tira está en su origen: se gira si el paisaje quedara mirando al camino
                        if (lado * (go.GetComponent<Renderer>().bounds.center.z - z) < 0f) go.transform.rotation *= Quaternion.Euler(0f, 180f, 0f);
                        Pintar(go, 0, mat);
                        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }

            if (cultura == "Archivo") Ecos(raiz, amb, borde, x0, x1);

            // Terreno fuera del camino (a los lados y antes/después del recorrido), nunca debajo: el cenote y las caídas siguen viéndose.
            ColorUtility.TryParseHtmlString(amb.terreno, out Color ct);
            var mt = Mat(ct);
            mt.SetFloat("_Smoothness", amb.liso);
            float lejos = 450f, y = amb.suelo - 0.03f;
            Terreno(raiz, "Terreno_D", new Vector3(x0 - lejos, y, borde), new Vector3(x1 + lejos, y, borde + lejos), mt);
            Terreno(raiz, "Terreno_I", new Vector3(x0 - lejos, y, -borde - lejos), new Vector3(x1 + lejos, y, -borde), mt);
            Terreno(raiz, "Terreno_Antes", new Vector3(x0 - lejos, y, -borde), new Vector3(ini.min.x - 0.5f, y, borde), mt);
            Terreno(raiz, "Terreno_Despues", new Vector3(fin.max.x + 0.5f, y, -borde), new Vector3(x1 + lejos, y, borde), mt);
            // También entre el camino y los límites, salvo encima de los pozos (cenote, fondos por debajo del terreno) y de
            // los abismos. Con meseta, ese terreno es un bloque de roca con borde de hierba que llega hasta el valle.
            bool conMeseta = amb.meseta > amb.suelo;
            Material roca = null, hierba = null;
            if (conMeseta)
            {
                ColorUtility.TryParseHtmlString(amb.roca, out Color cr); roca = Mat(cr);
                ColorUtility.TryParseHtmlString(amb.hierba, out Color ch); hierba = Mat(ch);
            }
            int n = 0;
            void Dentro(float ax, float az, float bx, float bz)
            {
                if (bx - ax < 0.3f || bz - az < 0.3f) return;
                if (!conMeseta)
                {
                    Terreno(raiz, "Terreno_Dentro_" + (++n), new Vector3(ax, y, az), new Vector3(bx, y, bz), mt);
                    PeligroFuera(raiz, n, ax, az, bx, bz, y);
                    return;
                }
                var bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bloque.name = "Meseta_" + (++n);
                bloque.transform.SetParent(raiz, false);
                Object.DestroyImmediate(bloque.GetComponent<Collider>());
                float arriba = amb.meseta - 0.3f;
                bloque.transform.position = new Vector3((ax + bx) / 2f, (amb.suelo + arriba) / 2f, (az + bz) / 2f);
                bloque.transform.localScale = new Vector3(bx - ax, arriba - amb.suelo, bz - az);
                bloque.GetComponent<MeshRenderer>().sharedMaterial = roca;
                Terreno(raiz, "Meseta_Hierba_" + n, new Vector3(ax, amb.meseta + 0.1f, az), new Vector3(bx, amb.meseta + 0.1f, bz), hierba);
                PeligroFuera(raiz, n, ax, az, bx, bz, amb.meseta + 0.1f);
            }
            var pozos = GameObject.Find("Nivel").GetComponentsInChildren<Collider>()
                .Where(c => !c.isTrigger && c.bounds.max.y < (conMeseta ? amb.meseta : amb.suelo) - 0.1f).Select(c => c.bounds).ToList();
            foreach (var a in amb.abismos ?? new Vector2[0])
            {
                pozos.Add(new Bounds(new Vector3((a.x + a.y) / 2f, amb.suelo, 0f), new Vector3(a.y - a.x - 1f, 1f, 2f * borde + 2f)));
                Terreno(raiz, "Terreno_Abismo", new Vector3(a.x - 1f, y, -borde), new Vector3(a.y + 1f, y, borde), mt);   // fondo del valle bajo el puente
            }
            float desde = ini.min.x - 0.5f;
            foreach (var p in pozos.OrderBy(b => b.min.x))
            {
                float px0 = p.min.x - 0.5f, px1 = p.max.x + 0.5f;
                Dentro(desde, -borde, px0, borde);
                // a los lados del pozo sí hay terreno: solo queda abierta su boca
                Dentro(Mathf.Max(desde, px0), -borde, px1, p.min.z - 0.5f);
                Dentro(Mathf.Max(desde, px0), p.max.z + 0.5f, px1, borde);
                desde = Mathf.Max(desde, px1);
            }
            Dentro(desde, -borde, fin.max.x + 0.5f, borde);

            // Cielo degradado propio (bruma en el horizonte, azul en el cénit) y bruma exponencial, como el Integrante 4.
            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = amb.bruma;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 800f);
            RenderSettings.skybox = Cielo(cultura, amb);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            Color ambiente = amb.luz.maxColorComponent > 0f ? amb.luz : amb.bruma * 0.6f; ambiente.a = 1f;
            RenderSettings.ambientLight = ambiente;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = amb.bruma;
            RenderSettings.fogDensity = amb.densidad > 0f ? amb.densidad : 0.0055f;
            NocheArena(cultura, amb);
        }

        // Noche de la arena (como CultureDayLook/ArenaAmbience del Integrante 4): contraluz, postproceso de día y de noche,
        // brasas del acento en el suelo de la arena y AmbienteArena para fundir de una a otra al entrar el robot.
        static void NocheArena(string cultura, Ambiente amb)
        {
            ColorUtility.TryParseHtmlString(Acentos[cultura], out Color acento);
            var cam = Camera.main;
            var datos = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            datos.renderPostProcessing = true;

            var sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            sol.name = "Luz_Sol";
            sol.shadows = LightShadows.Soft;
            var contra = new GameObject("Luz_Contraluz").AddComponent<Light>();
            contra.type = LightType.Directional;
            contra.color = new Color(0.7f, 0.8f, 1f);
            contra.intensity = 0.25f;
            contra.transform.rotation = Quaternion.Euler(18f, -90f, 0f);   // desde el fondo de la arena hacia la cámara: roza las dos paredes por igual

            var dia = new GameObject("PostProceso").AddComponent<UnityEngine.Rendering.Volume>();
            dia.isGlobal = true; dia.weight = 1f; dia.sharedProfile = Perfil(cultura, false);
            var noche = new GameObject("PostProceso_Arena").AddComponent<UnityEngine.Rendering.Volume>();
            noche.isGlobal = true; noche.weight = 0f; noche.sharedProfile = Perfil(cultura, true);

            // el jefe está de pie en el suelo de la arena: las brasas salen de ahí (un rayo desde arriba chocaba con el techo
            // de los límites o de la caverna y las dejaba por encima del escenario)
            float xm = (ArenaInicioX + ArenaFinX) / 2f, ys = GameObject.FindWithTag("Jefe").transform.position.y;
            var brasas = Brasas(new Vector3(xm, ys + 0.1f, 0f), new Vector2(ArenaFinX - ArenaInicioX, ArenaFondo + 2f), acento);

            var a = new GameObject("AmbienteArena").AddComponent<AmbienteArena>();
            a.arenaInicioX = ArenaInicioX; a.arenaFinX = ArenaFinX;
            a.lucesArena = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.name.StartsWith("Luz_Caverna")).ToArray();
            a.sol = sol; a.contraluz = contra; a.camara = cam; a.brasas = brasas; a.volumenDia = dia; a.volumenNoche = noche;
            a.solDia = sol.color; a.solDiaIntensidad = sol.intensity;
            a.contraluzDia = contra.color; a.contraluzDiaIntensidad = contra.intensity;
            a.ambienteDia = RenderSettings.ambientLight; a.brumaDia = RenderSettings.fogColor; a.brumaDiaDensidad = RenderSettings.fogDensity;
            var sonoro = a.gameObject.AddComponent<AmbienteSonoro>();
            sonoro.ambiente = a;
            sonoro.recorrido = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioAmbiente + AmbienteDe(cultura) + ".wav");
            sonoro.arena = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioAmbiente + "amb_arena_jefe.wav");
            a.solNoche = Color.Lerp(new Color(0.5f, 0.55f, 0.75f), acento, 0.15f);
            a.contraluzNoche = acento;
            a.contraluzNocheIntensidad = 1.6f;
            a.ambienteNoche = Color.Lerp(new Color(0.03f, 0.03f, 0.04f), acento, 0.08f);
            a.brumaNoche = Color.Lerp(new Color(0.01f, 0.01f, 0.015f), acento, 0.06f);
            a.brumaNocheDensidad = 0.02f;

            // la oscuridad que pide un jefe (Camazotz en su fase 2): postproceso propio y el suelo de la arena deja de brillar
            if (cultura == "Mayas")
            {
                var osc = new GameObject("PostProceso_Oscuridad").AddComponent<UnityEngine.Rendering.Volume>();
                osc.isGlobal = true; osc.weight = 0f; osc.priority = 2f; osc.sharedProfile = PerfilOscuridad(cultura);
                a.volumenOscuridad = osc;
                string losa = cultura.ToLowerInvariant() + "_arena_platform";
                a.brilloSuelo = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                    .Where(r => r.sharedMaterial != null && r.sharedMaterial.name == losa && r.bounds.center.x > ArenaInicioX && r.bounds.center.x < ArenaFinX).ToArray();
            }
        }

        // Caverna apagada: mucha menos exposición, algo desaturada y con la viñeta cerrada. Lo que brilla (ojos, vetas de lava,
        // brasas) sigue viéndose gracias al bloom de la noche.
        static UnityEngine.Rendering.VolumeProfile PerfilOscuridad(string cultura)
        {
            string ruta = Arte + cultura + "/Materiales/" + cultura.ToLowerInvariant() + "_oscuridad.asset";
            AssetDatabase.DeleteAsset(ruta);
            var p = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(p, ruta);
            var color = p.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            color.postExposure.Override(-1.4f);
            color.saturation.Override(-10f);   // la lava y los ojos siguen siendo rojos
            var vin = p.Add<UnityEngine.Rendering.Universal.Vignette>(true);
            vin.intensity.Override(0.55f);
            vin.smoothness.Override(0.5f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            return p;
        }

        static UnityEngine.Rendering.VolumeProfile Perfil(string cultura, bool deNoche)
        {
            string ruta = Arte + cultura + "/Materiales/" + cultura.ToLowerInvariant() + (deNoche ? "_noche" : "_dia") + ".asset";
            AssetDatabase.DeleteAsset(ruta);
            var p = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(p, ruta);
            var bloom = p.Add<UnityEngine.Rendering.Universal.Bloom>(true);
            bloom.threshold.Override(deNoche ? 0.9f : 1.1f);
            bloom.intensity.Override(deNoche ? 1.4f : 0.35f);
            bloom.scatter.Override(deNoche ? 0.7f : 0.6f);
            p.Add<UnityEngine.Rendering.Universal.Tonemapping>(true).mode.Override(deNoche ? UnityEngine.Rendering.Universal.TonemappingMode.ACES : UnityEngine.Rendering.Universal.TonemappingMode.Neutral);
            var color = p.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            color.postExposure.Override(deNoche ? 0.3f : 0.1f);
            color.contrast.Override(deNoche ? 15f : 6f);
            if (!deNoche) color.saturation.Override(8f);
            if (deNoche) p.Add<UnityEngine.Rendering.Universal.Vignette>(true).intensity.Override(0.38f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            return p;
        }

        static GameObject Brasas(Vector3 centro, Vector2 area, Color color)
        {
            var go = new GameObject("Brasas_Arena");
            go.transform.position = centro;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // suben
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 7f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = color * 3f;   // HDR: el bloom las hace brillar
            main.maxParticles = 1500;
            main.prewarm = true;
            var emision = ps.emission;
            emision.rateOverTime = 120f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.scale = new Vector3(area.x, area.y, 0.5f);
            var ruido = ps.noise;
            ruido.enabled = true;
            ruido.strength = 0.4f;
            string ruta = Arte + "Brasa.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(mat, ruta); }
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            go.SetActive(false);
            return go;
        }

        // El terreno a los lados del camino se atravesaba sin más. Ahora, bajo su superficie, una zona de daño por permanencia
        // (tag Contaminacion, el contrato del Integrante 1): rozarlo no pasa nada, quedarse dentro quita vida. Solo donde hay
        // ese terreno: la boca de los pozos (el cenote del glifo) y los abismos quedan libres. Capa Ignore Raycast: no tapa
        // la vista de los Observadores ni frena la cámara.
        static void PeligroFuera(Transform padre, int n, float ax, float az, float bx, float bz, float superficie)
        {
            const float encima = 0.45f, debajo = 2.5f, celda = 1f;
            // nada donde el robot puede estar de pie a esa altura (el camino del Archivo va a ras del terreno, chinampas...):
            // celdas de 1 m libres de piezas sólidas a esa altura (el camino, senderos laterales, plazas...)
            Physics.SyncTransforms();
            var suelos = GameObject.Find("Nivel").GetComponentsInChildren<Collider>()
                .Where(c => !c.isTrigger && !c.name.StartsWith("Peligro") && c.bounds.max.y >= superficie - debajo && c.bounds.min.y <= superficie + 3f)
                .Select(c => c.bounds).ToArray();
            int nx = Mathf.Max(1, Mathf.RoundToInt((bx - ax) / celda)), nz = Mathf.Max(1, Mathf.RoundToInt((bz - az) / celda));
            float dx = (bx - ax) / nx, dz = (bz - az) / nz;
            bool Libre(int i, int k)
            {
                float x0 = ax + i * dx, z0 = az + k * dz;
                return !suelos.Any(b => b.max.x > x0 && b.min.x < x0 + dx && b.max.z > z0 && b.min.z < z0 + dz);
            }
            // tiras por filas, y filas iguales seguidas en un solo rectángulo
            // fuera de Paisaje (que es sólo decorado, sin colliders): su propia raíz bajo el nivel
            var nivel = GameObject.Find("Nivel").transform;
            var raizPeligro = nivel.Find("PeligroFuera");
            if (raizPeligro == null) { raizPeligro = new GameObject("PeligroFuera").transform; raizPeligro.SetParent(nivel, false); }
            padre = raizPeligro;
            var abiertos = new System.Collections.Generic.Dictionary<(int, int), int>();   // (i0, i1) -> fila donde empieza
            int m = 0;
            void Cerrar((int i0, int i1) tira, int k0, int k1)
            {
                var go = new GameObject("Peligro_Fuera_" + n + "_" + (++m)) { layer = CapaIgnoreRaycast };
                go.transform.SetParent(padre, false);
                float x0 = ax + tira.i0 * dx, x1 = ax + tira.i1 * dx, z0 = az + k0 * dz, z1 = az + k1 * dz;
                go.transform.position = new Vector3((x0 + x1) / 2f, superficie + (encima - debajo) / 2f, (z0 + z1) / 2f);
                var caja = go.AddComponent<BoxCollider>();
                caja.isTrigger = true;
                caja.size = new Vector3(x1 - x0, encima + debajo, z1 - z0);
                go.AddComponent<SueloPeligroso>().superficie = superficie;
            }
            for (int k = 0; k <= nz; k++)
            {
                var fila = new System.Collections.Generic.HashSet<(int, int)>();
                if (k < nz)
                    for (int i = 0; i < nx;)
                    {
                        if (!Libre(i, k)) { i++; continue; }
                        int i0 = i;
                        while (i < nx && Libre(i, k)) i++;
                        fila.Add((i0, i));
                    }
                foreach (var t in abiertos.Keys.Where(t => !fila.Contains(t)).ToList()) { Cerrar(t, abiertos[t], k); abiertos.Remove(t); }
                foreach (var t in fila) if (!abiertos.ContainsKey(t)) abiertos[t] = k;
            }
        }

        // Suelo que pisa el robot bajo cada zona de daño (se pone al final para que los detalles y las sombras, que miran
        // hacia abajo buscando el terreno, no lo confundan con el camino). En el Archivo, además, rayos y chispas de tinta.
        static void SuelosPeligro(string cultura)
        {
            var raiz = GameObject.Find("PeligroFuera");
            if (raiz == null) return;
            bool archivo = cultura == "Archivo";
            Material chispas = null;
            if (archivo)
            {
                MaterialBrillo();
                chispas = MaterialParticulas("Assets/Integrante3/Niveles/Materiales/M_Chispas_Tinta.mat",
                    AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Camazotz/Texturas/T_Brillo.png"), true);
            }
            // donde el terreno queda por debajo de la zona de caída (el lago de los Aztecas) caer ya es perder: ahí no hace falta
            var caida = GameObject.Find("ZonaCaida")?.GetComponent<Collider>();
            foreach (var z in raiz.GetComponentsInChildren<SueloPeligroso>())
            {
                if (caida != null && z.superficie - 0.5f <= caida.bounds.max.y) { Object.DestroyImmediate(z.gameObject); continue; }
                var caja = z.GetComponent<BoxCollider>();
                var suelo = new GameObject("Peligro_Suelo") { layer = LayerMask.NameToLayer("Entorno") };
                suelo.transform.SetParent(z.transform, false);
                suelo.transform.position = new Vector3(z.transform.position.x, z.superficie - 0.25f, z.transform.position.z);
                suelo.AddComponent<BoxCollider>().size = new Vector3(caja.size.x, 0.5f, caja.size.z);
                if (archivo) Chispas(z.transform, caja.size.x, caja.size.z, z.superficie, chispas);
            }
            if (raiz.transform.childCount == 0) { Object.DestroyImmediate(raiz); return; }
            if (!archivo) return;
            var rayos = raiz.AddComponent<RayosSuelo>();
            rayos.material = MaterialParticulas("Assets/Integrante3/Niveles/Materiales/M_Rayo_Tinta.mat", null, true);
        }

        static void Chispas(Transform zona, float ancho, float fondo, float y, Material mat)
        {
            var go = new GameObject("Peligro_Chispas");
            go.transform.SetParent(zona, false);
            go.transform.position = new Vector3(zona.position.x, y + 0.05f, zona.position.z);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.35f, 1f, 1f), new Color(1f, 0.3f, 0.6f, 1f));
            main.gravityModifier = -0.05f;
            main.maxParticles = 500;
            var emision = ps.emission;
            emision.rateOverTime = Mathf.Clamp(ancho * fondo * 0.08f, 4f, 260f);
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.scale = new Vector3(ancho, 0.02f, fondo);
            forma.rotation = new Vector3(-90f, 0f, 0f);   // sale hacia arriba
            forma.randomDirectionAmount = 0.4f;
            var ruido = ps.noise;
            ruido.enabled = true; ruido.strength = 0.6f; ruido.frequency = 1.5f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.15f; r.lengthScale = 2f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = mat;
        }

        static void Terreno(Transform padre, string nombre, Vector3 min, Vector3 max, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = new Vector3((min.x + max.x) / 2f, min.y - 0.1f, (min.z + max.z) / 2f);
            go.transform.localScale = new Vector3(max.x - min.x, 0.2f, max.z - min.z);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material Cielo(string cultura, Ambiente amb)
        {
            string dir = Arte + cultura + "/Materiales/", ruta = dir + cultura.ToLowerInvariant() + "_cielo.mat", rutaTex = dir + cultura.ToLowerInvariant() + "_cielo_degradado.asset";
            const int alto = 256;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex);   // se reutiliza para que no cambie su GUID
            bool nueva = tex == null;
            if (nueva) tex = new Texture2D(4, alto, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = cultura + "_cielo_degradado" };
            for (int y = 0; y < alto; y++)
            {
                float v = (y + 0.5f) / alto, t = Mathf.Clamp01((v - 0.5f) * 2f);   // 0 en el horizonte, 1 en el cénit
                Color c = Color.Lerp(amb.bruma, amb.cielo, Mathf.SmoothStep(0f, 1f, Mathf.Pow(t, 0.55f)));
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            if (nueva) AssetDatabase.CreateAsset(tex, rutaTex); else EditorUtility.SetDirty(tex);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null) { mat = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(mat, ruta); }
            mat.mainTexture = tex;
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            mat.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Material Lit por juego de mapas horneados (como KitMaterial del Integrante 4): albedo con suavidad en el alfa,
        // normal, oclusión y, en la arena, emisión de las grietas.
        // GDD, nivel 8: "Ecos de las siete culturas. Fondo: fragmentos de cada escenario anterior, a medio borrar."
        // La capa lejana del Archivo son tiras de paisaje de los niveles 1-7 (las de Mesopotamia, Egipto, Grecia y China
        // del Integrante 4, solo leídas; las de Mayas, Aztecas e Incas, propias) con el shader EcoBorrado: su albedo
        // apagado y violeta, comido por manchas de tinta hacia las puntas y hacia arriba. Cada una flota algo torcida.
        static readonly (string cultura, string carpeta)[] Culturas7 =
        {
            ("Mesopotamia", "Assets/Integrante4/Art/Mesopotamia/"), ("Egipto", "Assets/Integrante4/Art/Egipto/"),
            ("Grecia", "Assets/Integrante4/Art/Grecia/"), ("China", "Assets/Integrante4/Art/China/"),
            ("Mayas", Arte + "Mayas/"), ("Aztecas", Arte + "Aztecas/"), ("Incas", Arte + "Incas/"),
        };
        public const string ShaderEco = "UNIT404/Archivo/EcoBorrado";

        static void Ecos(Transform raiz, Ambiente amb, float borde, float x0, float x1)
        {
            var shader = Shader.Find(ShaderEco);
            if (shader == null) { Debug.LogWarning("Integrante 3: falta el shader " + ShaderEco); return; }
            string matDir = Arte + "Archivo/Materiales";
            if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(Arte + "Archivo", "Materiales");
            var ecos = new GameObject("Ecos_Siete_Culturas").transform;
            ecos.SetParent(raiz, false);
            float s = CapaEscala[1], z0 = borde + CapaHueco[2];
            // flotan por encima de las estanterías de la capa media: asoman como apariciones en la oscuridad
            var medias = raiz.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Paisaje_mid")).ToArray();
            float techo = medias.Length > 0 ? medias.Max(r => r.bounds.max.y) : amb.suelo + 20f;
            var lados = new[] { 1, -1, 1, -1, 1, -1, 1 };
            int porLado = 4;
            for (int i = 0; i < Culturas7.Length; i++)
            {
                var (cultura, carpeta) = Culturas7[i];
                string malla = cultura.ToLowerInvariant() + "_bg_mid";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + malla + ".fbx");
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + malla + "_albedo.png");
                if (prefab == null || albedo == null) { Debug.LogWarning("Integrante 3: falta el paisaje de " + cultura + " para su eco"); continue; }
                int lado = lados[i], k = i / 2;                      // derecha: 0,2,4,6; izquierda: 1,3,5
                int n = lado > 0 ? porLado : Culturas7.Length - porLado;
                float x = x0 + (k + 0.5f) * (x1 - x0) / n;

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ecos);
                go.name = "Eco_" + cultura;
                go.transform.localScale = Vector3.one * s;
                go.transform.position = new Vector3(x, 0f, lado * (z0 + (i % 2) * 6f));
                go.transform.rotation = lado > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);   // su suelo, horizontal
                if (lado * (go.GetComponent<Renderer>().bounds.center.z - go.transform.position.z) < 0f) go.transform.rotation *= Quaternion.Euler(0f, 180f, 0f);
                var caja = go.GetComponent<Renderer>().bounds;     // flota entero sobre las estanterías
                go.transform.position += Vector3.up * (techo + 7f + (i % 3) * 2.5f - caja.min.y);   // asoma también su roca

                string ruta = matDir + "/eco_" + cultura.ToLowerInvariant() + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, ruta); }
                mat.shader = shader;
                var b = go.GetComponent<Renderer>().bounds;
                mat.SetTexture("_BaseMap", albedo);
                mat.SetVector("_Tramo", new Vector4(b.min.x, b.max.x, b.min.y, b.size.y));
                mat.SetFloat("_Borrado", 0.6f + (i % 3) * 0.03f);
                EditorUtility.SetDirty(mat);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

                // la tierra que se llevó consigo: una isla de roca arrancada bajo el fragmento y trozos sueltos que caen
                string rutaBase = matDir + "/eco_base_" + cultura.ToLowerInvariant() + ".mat";
                var mb = AssetDatabase.LoadAssetAtPath<Material>(rutaBase);
                if (mb == null) { mb = new Material(shader); AssetDatabase.CreateAsset(mb, rutaBase); }
                mb.shader = shader;
                mb.SetTexture("_BaseMap", null);
                mb.SetColor("_Tinte", RocaEco[i]);
                mb.SetFloat("_Desaturar", 0.3f);
                mb.SetFloat("_Luz", 0.25f);
                mb.SetFloat("_Vetas", 1f);
                mb.SetVector("_Tramo", new Vector4(b.min.x, b.max.x, b.min.y, b.size.y));
                mb.SetFloat("_Borrado", 0.62f + (i % 3) * 0.03f);
                EditorUtility.SetDirty(mb);
                var rnd = new System.Random(1000 + i * 77);
                float hondo = 10f + (float)rnd.NextDouble() * 6f;
                // la tapa de la isla es la planta del suelo del fragmento (sus vértices más bajos), no una elipse
                var suelo = Planta(go);
                var isla = new GameObject("Eco_Base_" + cultura, typeof(MeshFilter), typeof(MeshRenderer));
                isla.transform.SetParent(ecos, false);
                isla.transform.position = new Vector3(suelo.center.x, suelo.min.y - 0.05f, suelo.center.z);
                isla.GetComponent<MeshFilter>().sharedMesh = MallaIsla(suelo.extents.x, suelo.extents.z, hondo, rnd);
                var ri = isla.GetComponent<MeshRenderer>();
                ri.sharedMaterial = mb; ri.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ri.receiveShadows = false;
                for (int t2 = 0; t2 < 7; t2++)
                {
                    var trozo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(trozo.GetComponent<Collider>());
                    trozo.name = "Eco_Trozo_" + cultura + "_" + (t2 + 1);
                    trozo.transform.SetParent(ecos, false);
                    float u = (float)rnd.NextDouble() * 2f - 1f, w = (float)rnd.NextDouble() * 2f - 1f;
                    trozo.transform.position = isla.transform.position + new Vector3(u * suelo.extents.x * 0.4f, -hondo * (0.9f + (float)rnd.NextDouble() * 0.7f), w * suelo.extents.z * 0.35f);
                    trozo.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f);
                    trozo.transform.localScale = Vector3.one * (0.8f + (float)rnd.NextDouble() * 2.2f);
                    var rt = trozo.GetComponent<MeshRenderer>();
                    rt.sharedMaterial = mb; rt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rt.receiveShadows = false;
                }
            }
        }

        // Roca bajo cada eco, del color de la tierra de su cultura (barro, arena, mármol, loess, selva, chinampa, granito).
        static readonly Color[] RocaEco =
        {
            new Color(0.34f, 0.26f, 0.21f), new Color(0.44f, 0.36f, 0.26f), new Color(0.40f, 0.39f, 0.40f), new Color(0.36f, 0.29f, 0.24f),
            new Color(0.26f, 0.23f, 0.19f), new Color(0.29f, 0.26f, 0.22f), new Color(0.33f, 0.32f, 0.30f),
        };

        // Planta del suelo de un fragmento (en el mundo): entre los 4 m más bajos, la franja de 0,4 m de alto más ancha.
        // No vale la de los vértices más bajos: en Grecia una pieza baja casi 2 m por debajo del suelo de la tira.
        static Bounds Planta(GameObject go)
        {
            var mf = go.GetComponentInChildren<MeshFilter>();
            var vs = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
            float min = vs.Min(v => v.y);
            Bounds mejor = default; float ancho = -1f;
            for (float y = min; y < min + 4f; y += 0.2f)
            {
                var franja = vs.Where(v => v.y >= y && v.y < y + 0.4f).ToArray();
                if (franja.Length < 4) continue;
                var b = new Bounds(franja[0], Vector3.zero);
                foreach (var v in franja) b.Encapsulate(v);
                if (b.size.x > ancho + 0.5f) { ancho = b.size.x; mejor = b; }   // a igual ancho, la más baja
            }
            return mejor;
        }

        // Isla flotante: tapa = rectángulo redondeado de semiejes (ax, az) que calza con el suelo del fragmento, un borde de
        // tierra casi vertical y por debajo roca que se estrecha irregular hasta una punta.
        static Mesh MallaIsla(float ax, float az, float hondo, System.Random rnd)
        {
            const int lados = 56;
            float[] alto = { 0f, -1.2f, -hondo * 0.3f, -hondo * 0.55f, -hondo * 0.78f, -hondo * 0.95f };
            float[] cierra = { 1.02f, 1f, 0.8f, 0.55f, 0.32f, 0.14f };
            var v = new System.Collections.Generic.List<Vector3> { new Vector3(0f, 0f, 0f) };
            var tri = new System.Collections.Generic.List<int>();
            for (int j = 0; j < alto.Length; j++)
                for (int s = 0; s < lados; s++)
                {
                    float a = s * Mathf.PI * 2f / lados, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.25f) * ax, z = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.25f) * az;   // rectángulo redondeado
                    float ruido = j == 0 ? 1f : j == 1 ? 0.97f + (float)rnd.NextDouble() * 0.05f : 0.8f + (float)rnd.NextDouble() * 0.4f;
                    float fx = cierra[j] * ruido, fz = Mathf.Min(1.02f, cierra[j] * 1.3f) * ruido;   // a lo largo se estrecha antes que a lo ancho
                    float y = alto[j] + (j < 2 ? 0f : ((float)rnd.NextDouble() - 0.5f) * hondo * 0.1f);
                    v.Add(new Vector3(x * fx, y, z * fz));
                }
            int punta = v.Count; v.Add(new Vector3(((float)rnd.NextDouble() - 0.5f) * ax * 0.1f, -hondo * 1.12f, 0f));
            for (int s = 0; s < lados; s++) { int n = (s + 1) % lados; tri.AddRange(new[] { 0, 1 + n, 1 + s }); }
            for (int j = 0; j < alto.Length - 1; j++)
                for (int s = 0; s < lados; s++)
                {
                    int n = (s + 1) % lados, a0 = 1 + j * lados, a1 = 1 + (j + 1) * lados;
                    tri.AddRange(new[] { a0 + s, a0 + n, a1 + n, a0 + s, a1 + n, a1 + s });
                }
            int ult = 1 + (alto.Length - 1) * lados;
            for (int s = 0; s < lados; s++) { int n = (s + 1) % lados; tri.AddRange(new[] { ult + s, ult + n, punta }); }
            var m = new Mesh { name = "IslaEco" };
            m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            m.SetUVs(0, v.Select(p => new Vector2(p.x * 0.1f, p.y * 0.1f)).ToList());
            return m;
        }

        static Material MaterialKit(string cultura, string mapas)
        {
            string dir = Arte + cultura + "/", matDir = dir + "Materiales";
            if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(Arte + cultura, "Materiales");
            string ruta = matDir + "/" + mapas + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, ruta); }
            var albedo = Mapa(dir + mapas + "_albedo.png", false, false);
            var normal = Mapa(dir + mapas + "_normal.png", true, false);
            var emision = Mapa(dir + mapas + "_emission.png", false, false);
            var oclusion = Mapa(dir + mapas + "_occlusion.png", false, true);
            mat.color = Color.white;
            mat.SetTexture("_BaseMap", albedo);
            var imp = AssetImporter.GetAtPath(dir + mapas + "_albedo.png") as TextureImporter;
            bool suavAlfa = imp != null && imp.DoesSourceTextureHaveAlpha();
            mat.SetFloat("_Smoothness", suavAlfa ? 1f : 0.15f);
            mat.SetFloat("_SmoothnessTextureChannel", suavAlfa ? 1f : 0f);
            if (suavAlfa) mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); else mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            mat.SetTexture("_OcclusionMap", oclusion);
            if (oclusion != null) mat.EnableKeyword("_OCCLUSIONMAP"); else mat.DisableKeyword("_OCCLUSIONMAP");
            mat.SetTexture("_BumpMap", normal);
            if (normal != null) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");
            mat.SetTexture("_EmissionMap", emision);
            mat.SetColor("_EmissionColor", emision != null ? Color.white * 3f : Color.black);
            if (emision != null) mat.EnableKeyword("_EMISSION"); else mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = emision != null ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D Mapa(string ruta, bool esNormal, bool lineal)
        {
            var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (imp == null) return null;
            var tipo = esNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool srgb = !esNormal && !lineal;
            if (imp.textureType != tipo || imp.sRGBTexture != srgb || imp.anisoLevel < 8 || imp.alphaIsTransparency)
            {
                imp.textureType = tipo; imp.sRGBTexture = srgb; imp.anisoLevel = 8; imp.alphaIsTransparency = false;
                imp.maxTextureSize = Mathf.Max(imp.maxTextureSize, 2048);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }


        // ======================= Vocabulario del constructor =======================

        static int Capa(string nombre)
        {
            int i = LayerMask.NameToLayer(nombre);
            if (i < 0) { Debug.LogWarning("Capa '" + nombre + "' no existe, uso Default"); return 0; }
            return i;
        }

        static void PonerTag(GameObject go, string tag)
        {
            if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tag) < 0) { Debug.LogWarning("Tag '" + tag + "' no existe"); return; }
            go.tag = tag;
        }

        static Material Mat(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c;
            return m;
        }

        static GameObject Hacer(Transform padre, string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Color color, string capa)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            go.transform.localScale = escala;
            go.layer = Capa(capa);
            go.GetComponent<Renderer>().sharedMaterial = Mat(color);
            return go;
        }

        // Bloque sólido centrado en (x, y, z) de ancho w, alto h y fondo d.
        static GameObject Solido(Transform p, string nombre, float x, float y, float w, float h, Color? color = null, float z = 0f, float d = Fondo)
            => Hacer(p, nombre, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, d), color ?? Piedra, "Entorno");

        // Suelo del camino principal de x0 a x1 con la cara de arriba a la altura y.
        static void Suelo(Transform p, string nombre, float x0, float x1, float y)
            => Solido(p, nombre, (x0 + x1) / 2f, y - 0.5f, x1 - x0, 1f);

        static GameObject Etiquetado(Transform p, string nombre, string tag, PrimitiveType tipo, Vector3 pos, Vector3 escala, bool trigger, Color? color = null)
        {
            var go = Hacer(p, nombre, tipo, pos, escala, color ?? new Color(0.9f, 0.85f, 0.4f), "Entorno");
            PonerTag(go, tag);
            go.GetComponent<Collider>().isTrigger = trigger;
            return go;
        }

        static void Fragmentos(Transform p, float x0, float x1, int n, float y, float z)
        {
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? x0 : Mathf.Lerp(x0, x1, i / (float)(n - 1));
                var go = Hacer(p, "Fragmento_" + x.ToString("0"), PrimitiveType.Sphere, new Vector3(x, y, z), Vector3.one * 0.6f, new Color(0.3f, 0.9f, 0.5f), "Coleccionable");
                PonerTag(go, "Fragmento");
                go.GetComponent<Collider>().isTrigger = true;
            }
        }

        // Anillo Propulsor de cara al recorrido (+X), para atravesarlo volando.
        static void Anillo(Transform p, float x, float y, float z = 0f)
        {
            // Como Ring() del Integrante 4 (niveles 1-4): raíz con trigger esférico y PropulsorRing, que empuja hacia donde va
            // el robot y suaviza el impulso; el aro de hijo no gira (el arte de la cultura se pone sobre el aro).
            var go = new GameObject("AnilloPropulsor_" + x.ToString("0"));
            go.transform.SetParent(p, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.up = Vector3.right;
            go.layer = Capa("Coleccionable");
            PonerTag(go, "Propulsor");
            var esfera = go.AddComponent<SphereCollider>();
            esfera.radius = 1.25f; esfera.isTrigger = true;
            var aro = Hacer(go.transform, "AroVisual_" + x.ToString("0"), PrimitiveType.Cylinder, go.transform.position, new Vector3(2.5f, 0.15f, 2.5f), new Color(1f, 0.6f, 0.1f), "Coleccionable");
            Object.DestroyImmediate(aro.GetComponent<Collider>());
            aro.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            go.AddComponent<PropulsorRing>().visual = aro.transform;
        }

        static void Glifos(Transform p, Vector3[] pos)
        {
            for (int i = 0; i < pos.Length; i++)
            {
                var go = Hacer(p, "Glifo_" + (i + 1), PrimitiveType.Cube, pos[i], new Vector3(0.7f, 1f, 0.2f), new Color(0.95f, 0.9f, 0.6f), "Coleccionable");
                PonerTag(go, "Glifo");
                go.GetComponent<Collider>().isTrigger = true;
                go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // de cara al recorrido, como los aros (Integrante 4, T17)
            }
        }

        static void Guardia(Transform p, string nombre, Vector3 pos)
            => Etiquetado(p, nombre, "Observador", PrimitiveType.Capsule, pos, new Vector3(1f, 1.5f, 1f), false, new Color(0.8f, 0.2f, 0.2f)).layer = Capa("Enemigo");

        static GameObject Movil(Transform p, string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Vector3 recorrido, float velocidad, float desfase = 0f)
        {
            var go = Etiquetado(p, nombre, "Obstaculo", tipo, pos, escala, false, new Color(0.7f, 0.3f, 0.3f));
            var m = go.AddComponent<ObstaculoMovil>();
            m.recorrido = recorrido; m.velocidad = velocidad; m.desfase = desfase;
            return go;
        }

        // Pivote fijo arriba y un bloque colgando de largo `largo` que se balancea alrededor de `eje` (por defecto Z: en el
        // plano XY; con Vector3.right cruza el camino de lado a lado). Con `piedra` lleva una roca atada en la punta.
        static void Pendulo(Transform p, string nombre, Vector3 pivote, float largo, float angulo, float periodo, float desfase, float grosor = 0.4f,
            Vector3? eje = null, bool piedra = false)
        {
            var piv = new GameObject(nombre);
            piv.transform.SetParent(p, false);
            piv.transform.position = pivote;
            var pend = piv.AddComponent<ObstaculoPendulo>();
            pend.angulo = angulo; pend.periodo = periodo; pend.desfase = desfase;
            if (eje.HasValue) pend.eje = eje.Value;
            var cuerda = Etiquetado(piv.transform, nombre + "_Cuerpo", "Obstaculo", PrimitiveType.Cube, pivote + Vector3.down * largo / 2f, new Vector3(grosor, largo, grosor), false, Verde);
            cuerda.transform.SetParent(piv.transform, true);
            if (piedra)
                Etiquetado(piv.transform, "Roca_" + nombre, "Obstaculo", PrimitiveType.Sphere, pivote + Vector3.down * (largo + 0.35f), Vector3.one * 0.9f, false, Piedra);
        }

        static void Viento(Transform p, string nombre, Vector3 centro, Vector3 tam, Vector3 fuerza)
        {
            var go = Hacer(p, nombre, PrimitiveType.Cube, centro, tam, new Color(0.6f, 0.8f, 1f), "Entorno");
            go.GetComponent<Collider>().isTrigger = true;
            go.GetComponent<Renderer>().enabled = false;
            go.AddComponent<ZonaViento>().fuerza = fuerza;
            Rafagas(p, nombre, centro, tam, fuerza);
        }

        // Para que el viento se vea: rayas de aire que nacen en la cara de barlovento de la zona y la cruzan en la dirección
        // en que empuja (partículas estiradas por su velocidad, que aparecen y se desvanecen).
        static ParticleSystem Rafagas(Transform p, string nombre, Vector3 centro, Vector3 tam, Vector3 fuerza)
        {
            Vector3 dir = fuerza.normalized;
            float largo = Mathf.Abs(Vector3.Dot(tam, new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), Mathf.Abs(dir.z))));
            Vector3 cara = Vector3.Scale(tam, Vector3.one - new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), Mathf.Abs(dir.z))) + new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), Mathf.Abs(dir.z)) * 0.2f;
            float rapidez = Mathf.Clamp(fuerza.magnitude * 0.8f, 5f, 10f);

            var go = new GameObject(nombre + "_Rafagas");
            go.transform.SetParent(p, false);
            go.transform.position = centro;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(largo / rapidez * 0.8f, largo / rapidez * 1.05f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startColor = new Color(0.92f, 0.97f, 1f, 0.75f);
            main.maxParticles = 400;
            main.prewarm = true;

            var emision = ps.emission;
            emision.rateOverTime = Mathf.Clamp(cara.x * cara.y * cara.z / 0.2f * 1.8f, 30f, 150f);
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.position = -dir * largo / 2f;
            forma.scale = cara;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(dir.x * rapidez * 0.85f, dir.x * rapidez * 1.15f);
            vel.y = new ParticleSystem.MinMaxCurve(dir.y * rapidez * 0.85f, dir.y * rapidez * 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(dir.z * rapidez * 0.85f, dir.z * rapidez * 1.15f);

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.3f;
            r.lengthScale = 3f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = MaterialViento();
            ps.Play();
            return ps;
        }

        // Anillos y flecha de los empujes de los jefes (OndaEmpuje): sin textura, el color lo dan los vértices de la línea.
        static Material MaterialOnda()
        {
            const string carpeta = "Assets/Integrante3/Niveles/Materiales";
            if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles", "Materiales");
            return MaterialParticulas(carpeta + "/M_Onda_Empuje.mat", null, false);
        }

        static Material MaterialViento()
        {
            MaterialBrillo();   // genera la textura radial suave si falta
            const string carpeta = "Assets/Integrante3/Niveles/Materiales";
            if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles", "Materiales");
            return MaterialParticulas(carpeta + "/M_Viento.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Camazotz/Texturas/T_Brillo.png"), false);
        }

        // Humo de copal / ofrendas / charcos de tinta: zona de daño por permanencia (tag Contaminacion).
        static void Contaminacion(Transform p, string nombre, Vector3 centro, Vector3 tam)
        {
            var go = Hacer(p, nombre, PrimitiveType.Cube, centro, tam, new Color(0.3f, 0.3f, 0.3f), "Entorno");
            PonerTag(go, "Contaminacion");
            go.GetComponent<Collider>().isTrigger = true;
            go.GetComponent<Renderer>().enabled = false;
        }

        // Ojos de Camazotz en la fase 2: Unlit con color HDR (el bloom de la noche los hace brillar). Asset propio para que el
        // shader entre en la build.
        static Material MaterialOjos(Color color)
        {
            string ruta = Jefes + "Camazotz/Materiales/M_Camazotz_Ojos.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", color * 4f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Ojos de un jefe: Unlit con color HDR (el bloom los hace brillar) en las mallas "*Ojos*" del modelo.
        static void OjosBrillantes(GameObject modelo, string ruta, Color color, float intensidad = 2.2f)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", color * intensidad);
            EditorUtility.SetDirty(m);
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("Ojos")) r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray();
        }

        // Espejo de obsidiana de la espinilla de Tezcatlipoca: negro pulido con un brillo violeta (MAT_Tezca_Espejo del FBX).
        static void EspejoBrillante(GameObject modelo)
        {
            string ruta = Jefes + "Tezcatlipoca/Materiales/M_Tezca_Espejo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", new Color(0.02f, 0.01f, 0.03f));
            m.SetFloat("_Smoothness", 0.95f);
            m.SetFloat("_Metallic", 0.4f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.45f, 0.12f, 1f) * 1.3f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool cambio = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("MAT_Tezca_Espejo")) { mats[i] = m; cambio = true; }
                if (cambio) r.sharedMaterials = mats;
            }
        }

        // Punto más bajo de un modelo en la pose de su clip de reposo (los límites del FBX son los de la pose de importación,
        // que no siempre coincide con la del juego).
        // Cuánto se mete el modelo (en su pose de reposo) bajo la superficie de Entorno que tiene debajo: el mayor hundimiento.
        static float HundidoEnElLibro(GameObject modelo, Animator anim, string reposo)
        {
            bool activo = modelo.activeSelf;
            modelo.SetActive(true);
            var clip = anim.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.EndsWith(reposo));
            if (clip != null) clip.SampleAnimation(anim.gameObject, 0f);
            Physics.SyncTransforms();
            int entorno = LayerMask.GetMask("Entorno");
            float peor = 0f;
            foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                smr.BakeMesh(m, true);
                var vs = m.vertices;
                for (int i = 0; i < vs.Length; i += 3)
                {
                    Vector3 p = smr.transform.TransformPoint(vs[i]);
                    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 6f, entorno, QueryTriggerInteraction.Ignore))
                        peor = Mathf.Max(peor, h.point.y - p.y);
                }
                Object.DestroyImmediate(m);
            }
            modelo.SetActive(activo);
            return Mathf.Min(peor + 0.02f, 1.5f);
        }

        static float PieEnReposo(GameObject modelo, Animator anim, string reposo = "Reposo")
        {
            bool activo = modelo.activeSelf;
            modelo.SetActive(true);
            var clip = anim.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.EndsWith(reposo));
            if (clip != null) clip.SampleAnimation(anim.gameObject, 0f);
            float min = float.MaxValue;
            foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                smr.BakeMesh(m, true);
                foreach (var v in m.vertices) min = Mathf.Min(min, smr.transform.TransformPoint(v).y);
                Object.DestroyImmediate(m);
            }
            foreach (var mr in modelo.GetComponentsInChildren<MeshRenderer>()) min = Mathf.Min(min, mr.bounds.min.y);
            modelo.SetActive(activo);
            return min;
        }

        // Grieta en la pared de la caverna (lado -1: pared S, 1: pared N): tres tajos negros en zigzag y un hilo rojizo dentro
        // que Camazotz enciende antes de que salgan los murciélagos. Sin collider; su eje Z apunta hacia la arena.
        static Transform Grieta(Transform p, string nombre, Vector3 pos, int lado)
        {
            var g = new GameObject(nombre).transform;
            g.SetParent(p, false);
            g.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(0f, 0f, -lado)));
            g.localScale = Vector3.one * 1.5f;   // ~4 m de alto: se lee desde el otro extremo de la caverna
            var negro = MaterialUnlit("M_Grieta", new Color(0.01f, 0.01f, 0.012f));
            var brillo = MaterialUnlit("M_Grieta_Brillo", new Color(0.35f, 0.08f, 0.04f));
            (Vector3 pos, Vector3 tam, float giro)[] tajos = { (new Vector3(0f, 0.85f, 0f), new Vector3(0.32f, 1.1f, 0.06f), 14f),
                (new Vector3(0.1f, 0f, 0f), new Vector3(0.42f, 1f, 0.06f), -9f), (new Vector3(0f, -0.85f, 0f), new Vector3(0.26f, 1f, 0.06f), 18f) };
            foreach (var tj in tajos)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = "Tajo";
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(g, false);
                c.transform.localPosition = tj.pos;
                c.transform.localRotation = Quaternion.Euler(0f, 0f, tj.giro);
                c.transform.localScale = tj.tam;
                c.GetComponent<Renderer>().sharedMaterial = negro;
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = "Brillo";
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(c.transform, false);
                b.transform.localPosition = new Vector3(0f, 0f, 0.4f);
                b.transform.localScale = new Vector3(0.25f, 0.85f, 0.3f);
                b.GetComponent<Renderer>().sharedMaterial = brillo;
            }
            return g;
        }

        static Material MaterialMurcielago(string nombre, Color color, Color emision)
        {
            string ruta = Jefes + "Camazotz/Materiales/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.25f);
            m.SetFloat("_Cull", 0f);   // la membrana se ve por las dos caras
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // con EmissiveIsBlack URP apaga _EMISSION
            EditorUtility.SetDirty(m);
            return m;
        }

        // Humo de Tezcatlipoca: textura de bocanada (borde suave con ruido, blanca; el color lo pone la partícula) y
        // material URP Particles/Unlit transparente. Se generan una vez.
        // Partículas URP Particles/Unlit transparentes con la textura dada: aditivas (fuego) o con mezcla alfa (humo).
        static Material MaterialParticulas(string ruta, Texture2D tex, bool aditivo)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", aditivo ? new Color(1.2f, 1.2f, 1.2f, 1f) : Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", aditivo ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(aditivo ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // Roca de la lluvia de la fase 3: la piel de piedra de Supay con sus grietas de lava encendidas.
        static Material MaterialRocaArdiente()
        {
            string ruta = Jefes + "Supay/Materiales/M_Roca_Ardiente.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_SPY_Cuerpo_Color.png"));
            m.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.48f));
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_SPY_Cuerpo_Emission.png"));
            m.SetColor("_EmissionColor", new Color(3f, 1.4f, 0.5f));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Roca de la forma de Supay de El Olvido: la piedra de Supay teñida de tinta, con las grietas de fuego.
        static Material MaterialRocaTinta()
        {
            string ruta = Jefes + "El_Olvido/Materiales/M_Olvido_Roca.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_SPY_Cuerpo_Color.png"));
            m.SetColor("_BaseColor", new Color(0.13f, 0.11f, 0.16f));
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_SPY_Cuerpo_Emission.png"));
            m.SetColor("_EmissionColor", new Color(3f, 1.1f, 0.3f));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetFloat("_Smoothness", 0.35f);                       // tinta a medio secar
            EditorUtility.SetDirty(m);
            return m;
        }

        // Página arrancada que vuela: el pergamino de las páginas de la forma real, con un brillo tenue para leerse en la
        // penumbra del Archivo. Material aparte para no tocar el de la forma real.
        static Material MaterialPaginaVolando()
        {
            string ruta = Jefes + "El_Olvido/Materiales/M_Olvido_Pagina_Volando.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "El_Olvido/Texturas/T_Olvido_Pagina.png");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", new Color(0.55f, 0.48f, 0.38f));
            m.EnableKeyword("_EMISSION");
            // sin esto el editor de URP, al validar el material, lo da por "sin emisión" y le quita _EMISSION
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetFloat("_Smoothness", 0.1f);
            m.SetFloat("_Cull", 2f);                                  // la malla ya trae las dos caras
            EditorUtility.SetDirty(m);
            return m;
        }

        // Mancha de tinta en el suelo: borrón irregular con gotas satélite (alfa), Unlit transparente que se tiñe por objeto.
        static Material MaterialManchaTinta()
        {
            string tex = Jefes + "El_Olvido/Texturas/T_Olvido_Mancha.png", ruta = Jefes + "El_Olvido/Materiales/M_Olvido_Mancha.mat";
            if (!System.IO.File.Exists(tex))
            {
                const int n = 256;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var rnd = new System.Random(8);
                var gotas = new Vector3[14];
                for (int i = 0; i < gotas.Length; i++)
                {
                    double a = rnd.NextDouble() * Mathf.PI * 2, d = 0.55 + rnd.NextDouble() * 0.35;
                    gotas[i] = new Vector3((float)(System.Math.Cos(a) * d), (float)(System.Math.Sin(a) * d), 0.03f + (float)rnd.NextDouble() * 0.06f);
                }
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float ang = Mathf.Atan2(v, u), r = Mathf.Sqrt(u * u + v * v);
                        float borde = 0.42f + 0.1f * Mathf.PerlinNoise(Mathf.Cos(ang) * 2f + 5f, Mathf.Sin(ang) * 2f + 5f) + 0.06f * Mathf.Sin(ang * 7f + 1.3f) + 0.04f * Mathf.Sin(ang * 13f);
                        float a = Mathf.Clamp01((borde - r) * 40f);
                        foreach (var g in gotas) a = Mathf.Max(a, Mathf.Clamp01((g.z - Vector2.Distance(new Vector2(u, v), new Vector2(g.x, g.y))) * 60f));
                        a *= 0.85f + 0.15f * Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                System.IO.File.WriteAllBytes(tex, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tex);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            m.SetColor("_BaseColor", new Color(0.03f, 0.025f, 0.05f, 0.9f));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // Letras sueltas para la estela de las páginas: los trazos (canal rojo) del atlas de glifos de la tinta, en blanco con alfa.
        static Texture2D TexturaLetras()
        {
            string tex = Jefes + "El_Olvido/Texturas/T_Olvido_Letras.png";
            if (!System.IO.File.Exists(tex))
            {
                var g = new Texture2D(2, 2);
                g.LoadImage(System.IO.File.ReadAllBytes(Jefes + "El_Olvido/Texturas/T_Olvido_Glifos.png"));
                const int n = 512;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float r = g.GetPixelBilinear((x + 0.5f) / n, (y + 0.5f) / n).r;
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (r - 0.35f) * 3f)));
                    }
                System.IO.File.WriteAllBytes(tex, t.EncodeToPNG());
                Object.DestroyImmediate(t); Object.DestroyImmediate(g);
                AssetDatabase.ImportAsset(tex);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
        }

        // Bocanada suave: círculo de bordes difusos con ruido (humo y llamas). Se genera una vez.
        static Texture2D TexturaBocanada(string tex)
        {
            if (!System.IO.File.Exists(tex))
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(tex));
                const int n = 128;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float borde = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                        float ruido = 0.55f * Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f) + 0.3f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f + 1.3f) + 0.15f * Mathf.PerlinNoise(x * 0.33f + 5f, y * 0.33f);
                        float a = Mathf.Clamp01(Mathf.SmoothStep(0f, 1f, borde) * (0.35f + ruido) * 1.3f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                System.IO.File.WriteAllBytes(tex, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tex);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
        }

        static Material MaterialHumo()
        {
            string tex = Jefes + "Tezcatlipoca/Texturas/T_Humo.png", ruta = Jefes + "Tezcatlipoca/Materiales/M_Humo.mat";
            if (!System.IO.File.Exists(tex))
            {
                const int n = 128;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float borde = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                        float ruido = 0.55f * Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f) + 0.3f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f + 1.3f) + 0.15f * Mathf.PerlinNoise(x * 0.33f + 5f, y * 0.33f);
                        float a = Mathf.Clamp01(Mathf.SmoothStep(0f, 1f, borde) * (0.35f + ruido) * 1.3f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                System.IO.File.WriteAllBytes(tex, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tex);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);                                   // transparente, mezcla alfa
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // Un brillo (partícula fija, siempre de cara a la cámara) delante de cada ojo del modelo, sobre la piel que lo tapa,
        // hijo del hueso de la cabeza para seguir todas las animaciones. Los ojos se buscan como islas de la malla "Ojos".
        static ParticleSystem[] BrillosOjos(GameObject modelo, string hueso, Color color)
        {
            var ojos = modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.Contains("Ojos"));
            var cabeza = modelo.GetComponentsInChildren<Transform>(true).First(x => x.name == hueso);
            var piel = modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r != ojos && (r.name.Contains("Cabeza") || r.name.Contains("Head"))).ToArray();
            foreach (var viejo in cabeza.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Brillo_Ojo")).ToArray()) Object.DestroyImmediate(viejo.gameObject);

            var malla = new Mesh(); ojos.BakeMesh(malla, true);
            var vs = malla.vertices.Select(v => ojos.transform.TransformPoint(v)).ToArray();
            Vector3 frente = modelo.transform.forward, lado = modelo.transform.right;
            Vector3 centro = vs.Aggregate(Vector3.zero, (a, v) => a + v) / vs.Length;
            var tris = new System.Collections.Generic.List<Vector3>();
            foreach (var p in piel)
            {
                var m = new Mesh(); p.BakeMesh(m, true);
                var pv = m.vertices; var it = m.triangles;
                for (int i = 0; i < it.Length; i++) tris.Add(p.transform.TransformPoint(pv[it[i]]));
                Object.DestroyImmediate(m);
            }
            Object.DestroyImmediate(malla);

            var mat = MaterialBrillo();
            var res = new System.Collections.Generic.List<ParticleSystem>();
            float k = modelo.transform.parent != null ? modelo.transform.parent.lossyScale.y : 1f;   // la escala del jefe
            foreach (float s in new[] { -1f, 1f })   // un ojo a cada lado del centro
            {
                var isla = vs.Where(v => Vector3.Dot(v - centro, lado) * s > 0f).ToArray();
                Vector3 ojo = isla.Aggregate(Vector3.zero, (a, v) => a + v) / isla.Length;
                float d = 0f;                                         // hasta la piel que lo tapa, mirando al frente
                for (int i = 0; i + 2 < tris.Count; i += 3)
                {
                    float h = Rayo(ojo, frente, tris[i], tris[i + 1], tris[i + 2]);
                    if (h > 0f && h < 0.25f * k) d = Mathf.Max(d, h);
                }
                var go = new GameObject(s < 0f ? "Brillo_Ojo_L" : "Brillo_Ojo_R");
                go.transform.SetParent(cabeza, false);
                go.transform.position = ojo + frente * (d + 0.02f * k);
                go.transform.localScale = Vector3.one * k;                 // modo Local: el brillo crece con el jefe
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = true; main.duration = 1f; main.startLifetime = 100000f; main.startSpeed = 0f;
                main.startSize = 0.14f; main.startColor = color * 1.4f; main.maxParticles = 1;
                main.simulationSpace = ParticleSystemSimulationSpace.Local; main.scalingMode = ParticleSystemScalingMode.Local;
                main.playOnAwake = true;
                var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                var sh = ps.shape; sh.enabled = false;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                res.Add(ps);
            }
            return res.ToArray();
        }

        // Distancia a lo largo del rayo hasta el triángulo (Möller–Trumbore), o -1 si no lo corta.
        static float Rayo(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-8f) return -1f;
            float inv = 1f / det; Vector3 t = o - a;
            float u = Vector3.Dot(t, p) * inv; if (u < 0f || u > 1f) return -1f;
            Vector3 q = Vector3.Cross(t, e1);
            float v = Vector3.Dot(d, q) * inv; if (v < 0f || u + v > 1f) return -1f;
            return Vector3.Dot(e2, q) * inv;
        }

        // Cortina del encierro de la arena: dorada y translúcida (el mismo tono que la del Integrante 2), sin luz ni sombras.
        static Material MaterialBarrera()
        {
            const string carpeta = "Assets/Integrante3/Niveles/Materiales", ruta = carpeta + "/M_Barrera_Arena.mat";
            if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles", "Materiales");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", new Color(1f, 0.8f, 0.35f, 0.18f));
            m.SetFloat("_Surface", 1f);                                   // transparente, mezcla alfa
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);                                      // se ve desde los dos lados
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // Brillo suave y redondo (aditivo) para los ojos: textura radial generada una vez.
        static Material MaterialBrillo()
        {
            string tex = Jefes + "Camazotz/Texturas/T_Brillo.png", ruta = Jefes + "Camazotz/Materiales/M_Brillo_Ojos.mat";
            if (!System.IO.File.Exists(tex))
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(tex));
                const int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float r = Mathf.Sqrt(u * u + v * v);
                        float a = Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f) + 0.6f * Mathf.Clamp01(1f - r * 3f));
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                System.IO.File.WriteAllBytes(tex, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tex);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);                                   // transparente aditivo
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // Núcleo de los rayos y marcas de garra de Tezcatlipoca: URP Particles/Unlit aditivo, violeta HDR (brilla con bloom).
        static Material MaterialRayo()
        {
            string ruta = Jefes + "Tezcatlipoca/Materiales/M_Rayo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", new Color(0.55f, 0.25f, 1f) * 1.5f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);                                     // aditivo
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MaterialUnlit(string nombre, Color color)
        {
            string ruta = Jefes + "Camazotz/Materiales/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Murciélago de los enjambres (Art/Herramientas~/murcielago_camazotz.py): prefab con el modelo y su aleteo, un
        // trigger con tag Enemigo y MurcielagoCamazotz; los ojos con el material HDR de los de Camazotz.
        static GameObject PrefabMurcielago(Material ojos)
        {
            string fbx = Jefes + "Camazotz/Modelos/CMZ_Murcielago.fbx";
            if (AssetImporter.GetAtPath(fbx) == null) { Debug.LogWarning("Falta " + fbx + ": la fase 3 de Camazotz usará esferas"); return null; }
            // JefesImportEditor lo importa como Generic y deja el clip "Aleteo" en bucle
            var clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            string ruta = Jefes + "Camazotz/Animacion/AC_Murcielago.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
            if (ctrl == null || !ctrl.animationClips.Contains(clip))
            {
                if (ctrl != null) AssetDatabase.DeleteAsset(ruta);
                ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(ruta, clip);
                AssetDatabase.SaveAssets();
            }

            var raiz = new GameObject("Murcielago");
            PonerTag(raiz, "Enemigo");
            raiz.layer = Capa("Enemigo");
            var esfera = raiz.AddComponent<SphereCollider>();
            esfera.isTrigger = true;
            esfera.radius = 0.4f;
            raiz.AddComponent<Rigidbody>().isKinematic = true;
            raiz.AddComponent<MurcielagoCamazotz>();
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), raiz.transform);
            modelo.name = "Modelo";
            modelo.transform.localScale = Vector3.one * 1.5f;   // ~1 m de envergadura
            var anim = modelo.GetComponent<Animator>();
            if (anim == null) anim = modelo.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            // materiales propios con un brillo leve (membrana rojiza, pelaje violáceo): en la caverna a oscuras se ven como
            // siluetas encendidas y no solo por los ojos
            var pelaje = MaterialMurcielago("M_Murcielago_Pelaje", new Color(0.12f, 0.11f, 0.13f), new Color(0.09f, 0.06f, 0.14f));
            var membrana = MaterialMurcielago("M_Murcielago_Membrana", new Color(0.29f, 0.16f, 0.18f), new Color(0.65f, 0.13f, 0.08f));
            var hueso = MaterialMurcielago("M_Murcielago_Hueso", new Color(0.16f, 0.1f, 0.11f), new Color(0.25f, 0.08f, 0.06f));
            foreach (var rend in modelo.GetComponentsInChildren<Renderer>())
            {
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.sharedMaterials = rend.sharedMaterials.Select(m => m == null ? null : m.name.Contains("Ojo") ? ojos : m.name.Contains("Membrana") ? membrana
                    : m.name.Contains("Hueso") ? hueso : m.name.Contains("Pelaje") ? pelaje : m).ToArray();
            }
            if (!AssetDatabase.IsValidFolder(Jefes + "Camazotz/Prefabs")) AssetDatabase.CreateFolder(Jefes.TrimEnd('/') + "/Camazotz", "Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, Jefes + "Camazotz/Prefabs/PF_Murcielago.prefab");
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        // Amaru de Supay (Conceptos/Jefes/7_Supay/amaru): serpiente con cabeza de llama, cresta de oro, alas de plumas (de
        // adorno: no vuela) y cola de pez. Prefab
        // con el modelo (Reptar en bucle y Ataque), un trigger con tag Enemigo en la parte delantera y AmaruSupay; la piel
        // con las texturas horneadas (escamas, vientre ocre, grietas de lava) y los ojos encendidos.
        static GameObject PrefabAmaru()
        {
            string fbx = Jefes + "Supay/Modelos/Amaru.fbx";
            if (AssetImporter.GetAtPath(fbx) == null) { Debug.LogWarning("Falta " + fbx + ": Supay invocará esferas"); return null; }
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            string ruta = Jefes + "Supay/Animacion/AC_Amaru.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var (estado, clip) in new[] { ("Reptar", "AMR_Reptar"), ("Ataque", "AMR_Ataque") })
            {
                var st = sm.AddState(estado);
                st.motion = clips.First(c => c.name == clip);
                if (estado == "Reptar") sm.defaultState = st;
            }
            AssetDatabase.SaveAssets();

            var raiz = new GameObject("Amaru");
            PonerTag(raiz, "Enemigo");
            raiz.layer = Capa("Enemigo");
            var cap = raiz.AddComponent<CapsuleCollider>();
            cap.isTrigger = true; cap.direction = 2; cap.center = new Vector3(0f, 0.45f, -0.1f); cap.height = 1.9f; cap.radius = 0.4f;
            raiz.AddComponent<Rigidbody>().isKinematic = true;
            raiz.AddComponent<AmaruSupay>();
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), raiz.transform);
            modelo.name = "Modelo";
            modelo.transform.localScale = Vector3.one * 0.8f;     // ~3,5 m de largo, cabeza a ~0,9 m
            var anim = modelo.GetComponent<Animator>();
            if (anim == null) anim = modelo.AddComponent<Animator>();   // (?? no ve el null de Unity)
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;

            string dir = Jefes + "Supay/Materiales/";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string nombre, Shader s)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(dir + nombre + ".mat");
                if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, dir + nombre + ".mat"); }
                return m;
            }
            var piel = Mat("M_Amaru_Piel", lit);
            piel.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_AMR_Color.png"));
            piel.SetColor("_BaseColor", Color.white);
            piel.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_AMR_Normal.png"));
            piel.EnableKeyword("_NORMALMAP");
            piel.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_AMR_Emission.png"));
            piel.SetColor("_EmissionColor", Color.white * 3f);
            piel.EnableKeyword("_EMISSION");
            piel.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            piel.SetFloat("_Smoothness", 0.3f);
            var oro = Mat("M_Amaru_Oro", lit);
            oro.SetColor("_BaseColor", new Color(0.62f, 0.46f, 0.17f)); oro.SetFloat("_Metallic", 0.8f); oro.SetFloat("_Smoothness", 0.45f);
            oro.SetFloat("_Cull", 0f);
            var colmillo = Mat("M_Amaru_Colmillo", lit);
            colmillo.SetColor("_BaseColor", new Color(0.85f, 0.8f, 0.66f)); colmillo.SetFloat("_Smoothness", 0.5f);
            var pupila = Mat("M_Amaru_Pupila", lit);
            pupila.SetColor("_BaseColor", new Color(0.01f, 0.008f, 0.008f)); pupila.SetFloat("_Smoothness", 0.8f);
            var plumas = Mat("M_Amaru_Plumas", lit);              // alas de adorno: verde escama con puntas de ascuas
            plumas.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_AMR_Plumas.png"));
            plumas.SetColor("_BaseColor", Color.white);
            plumas.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "Supay/Texturas/T_AMR_Plumas_Emission.png"));
            plumas.SetColor("_EmissionColor", Color.white * 3f);
            plumas.EnableKeyword("_EMISSION");
            plumas.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            plumas.SetFloat("_Smoothness", 0.25f);
            var ojos = Mat("M_Amaru_Ojos", Shader.Find("Universal Render Pipeline/Unlit"));
            ojos.SetColor("_BaseColor", new Color(1f, 0.42f, 0.06f) * 2.2f);
            foreach (var m in new[] { piel, oro, colmillo, pupila, ojos, plumas }) EditorUtility.SetDirty(m);
            foreach (var rend in modelo.GetComponentsInChildren<Renderer>())
                rend.sharedMaterials = rend.sharedMaterials.Select(m => m == null ? null : m.name.Contains("Piel") ? piel : m.name.Contains("Plumas") ? plumas : m.name.Contains("Oro") ? oro
                    : m.name.Contains("Ojos") ? ojos : m.name.Contains("Pupila") ? pupila : m.name.Contains("Colmillo") ? colmillo : m).ToArray();

            if (!AssetDatabase.IsValidFolder(Jefes + "Supay/Prefabs")) AssetDatabase.CreateFolder(Jefes.TrimEnd('/') + "/Supay", "Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, Jefes + "Supay/Prefabs/PF_Amaru.prefab");
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        // El Libro gigante de El Olvido: el modelo 3D (libro.glb de los conceptos) a 11 x 1,4 x 14 m, con un collider de malla que
        // sigue las páginas curvas, así El Olvido y el robot se apoyan en ellas. Girado para que el lomo siga el avance del
        // nivel y la cabeza del libro quede al fondo: el robot lo lee derecho al llegar.
        static GameObject LibroOlvido(Transform p, Vector3 pos)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Jefes + "El_Olvido/Modelos/OLV_Libro.fbx");
            var libro = (GameObject)PrefabUtility.InstantiatePrefab(modelo, p);
            libro.name = "Libro_Olvido";
            libro.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, -90f, 0f));
            libro.transform.localScale = new Vector3(14f, 1.4f / 0.14f, 14f);
            libro.layer = Capa("Entorno");
            string ruta = Jefes + "El_Olvido/Materiales/M_Olvido_Libro.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, ruta); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Jefes + "El_Olvido/Texturas/OLV_Libro_albedo.png"));
            mat.color = Color.white;
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            var rend = libro.GetComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            libro.AddComponent<MeshCollider>().sharedMesh = libro.GetComponent<MeshFilter>().sharedMesh;
            return libro;
        }

        // Pieza solo visual, sin collider (agua, fondos).
        static void Decorado(Transform p, string nombre, Vector3 pos, Vector3 escala, Color color)
        {
            var go = Hacer(p, nombre, PrimitiveType.Cube, pos, escala, color, "Default");
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        // Plataforma lateral fuera del camino principal (mundo semiabierto) con dos fragmentos.
        static void SenderoLateral(Transform p, string nombre, float x, float y, float z)
        {
            Hacer(p, "SenderoLateral_" + nombre, PrimitiveType.Cube, new Vector3(x, y - 0.5f, z), new Vector3(14f, 1f, 6f), Muro, "Entorno");
            for (int i = 0; i < 2; i++)
            {
                var go = Hacer(p, "Fragmento_Lateral_" + nombre + "_" + (i + 1), PrimitiveType.Sphere, new Vector3(x - 3f + i * 6f, y + 1.2f, z), Vector3.one * 0.6f, new Color(0.3f, 0.9f, 0.5f), "Coleccionable");
                PonerTag(go, "Fragmento");
                go.GetComponent<Collider>().isTrigger = true;
            }
        }

        // Plataforma de llegada sólida (el Integrante 1 termina el nivel al aterrizar sobre un tag Plataforma) y un faro visible.
        static void Portal(Transform p, float x, float sueloY)
        {
            Etiquetado(p, "PortalLlegada", "Plataforma", PrimitiveType.Cube, new Vector3(x, sueloY - 0.18f, 0f), new Vector3(6f, 0.4f, 6f), false);
            var faro = Hacer(p, "PortalFaro", PrimitiveType.Cube, new Vector3(x, sueloY + 3.2f, 0f), new Vector3(0.4f, 5.6f, 0.4f), Color.white, "Default");
            Object.DestroyImmediate(faro.GetComponent<Collider>());
            // Zona de llegada como en los niveles 1-4 (ArrivalZone del Integrante 4): entrar al centro completa el nivel, sin
            // condición de velocidad; un círculo brillante (sin collider, color de la cultura en Interfaz) marca el sitio.
            var zona = new GameObject("ZonaLlegada");
            zona.transform.SetParent(p, false);
            zona.transform.position = new Vector3(x, sueloY + 2.5f, 0f);
            zona.layer = Capa("Entorno");
            var caja = zona.AddComponent<BoxCollider>();
            caja.isTrigger = true; caja.size = new Vector3(6f, 5f, 6f);
            zona.AddComponent<ArrivalZone>();
            var circulo = Hacer(p, "CirculoLlegada", PrimitiveType.Cylinder, new Vector3(x, sueloY + 0.05f, 0f), new Vector3(5f, 0.02f, 5f), Color.white, "Default");
            Object.DestroyImmediate(circulo.GetComponent<Collider>());
        }

        // Jefe en su arena: objeto con tag Jefe y capa Jefe, collider de cápsula y el modelo real como hijo.
        // `alto` es su altura a escala 1 (la del collider en local); `escala` agranda la raíz entera: modelo, collider y todo lo
        // que se le cuelgue después (las formas y modelos extra se miden en metros del mundo, ya con la escala puesta).
        static GameObject Jefe(Transform p, string nombre, string fbx, Vector3 pies, float alto, float escala = 1f, float yaw = -90f)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(p, false);
            go.transform.position = pies;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * escala;
            PonerTag(go, "Jefe");
            go.layer = Capa("Jefe");
            var col = go.AddComponent<CapsuleCollider>();
            col.height = alto; col.radius = alto * 0.25f; col.center = Vector3.up * alto / 2f;
            PonerSonidosJefe(go);

            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Jefes + fbx);
            if (modelo == null) { Debug.LogWarning("Jefe sin modelo: " + fbx); return go; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo, go.transform);
            inst.name = "Modelo";
            var rs = inst.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return go;
            Bounds b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
            float s = alto * escala / Mathf.Max(b.size.y, 0.01f);
            inst.transform.localScale *= s;
            inst.transform.position += Vector3.up * (pies.y - (b.min.y - pies.y) * s - pies.y);
            return go;
        }

        public const string AudioJefes = "Assets/Integrante3/Audio/Jefes";
        public const string AudioAmbiente = "Assets/Integrante3/Audio/Ambiente/";

        // Sonidos de los jefes (Audio/Jefes, generados con Audio/Herramientas~/generar_sonidos.py): cada jefe lleva todos,
        // porque El Olvido usa también los de los otros guardianes en sus formas.
        static void PonerSonidosJefe(GameObject jefe)
        {
            jefe.AddComponent<AudioSource>().playOnAwake = false;
            var s = jefe.AddComponent<Unit404.Integrante3.Jefes.SonidosJefe>();
            s.clips = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioJefes })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null).OrderBy(c => c.name).ToArray();
            if (s.clips.Length == 0) Debug.LogWarning("Sin sonidos de jefe en " + AudioJefes + " (ejecuta generar_sonidos.py)");
        }

        // Bucle de ambiente del recorrido de cada cultura (el de la arena es el mismo en los cuatro).
        public static string AmbienteDe(string cultura) => cultura switch
        {
            "Mayas" => "amb_5_mayas", "Aztecas" => "amb_6_aztecas", "Incas" => "amb_7_incas", _ => "amb_8_archivo",
        };

        // Segundo modelo dentro del mismo jefe (el jaguar de Tezcatlipoca, las formas de El Olvido), con los pies en el suelo.
        static GameObject ModeloExtra(Transform jefe, string nombre, string fbx, float alto)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Jefes + fbx);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo, jefe);
            inst.name = nombre;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            var rs = inst.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
            float s = alto / Mathf.Max(b.size.y, 0.01f);
            inst.transform.localScale *= s;
            inst.transform.position += Vector3.up * (-(b.min.y - jefe.position.y) * s);
            return inst;
        }

        // Guardián de otro integrante como forma de El Olvido: medido suelto (en la jerarquía escalada las mallas con huesos
        // miden mal), con el giro que su prefab le da para mirar a -X pasado a +Z (el frente de El Olvido), centrado y de pie.
        static GameObject ModeloGuardian(Transform jefe, string nombre, string fbx, string prefab, float alto)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (asset == null) return null;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            var enPrefab = p != null ? p.transform.Find("Modelo") : null;
            Quaternion giro = Quaternion.Euler(0f, 90f, 0f) * (enPrefab != null ? enPrefab.localRotation : Quaternion.identity);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = nombre;
            inst.transform.SetPositionAndRotation(Vector3.zero, jefe.rotation * giro);
            inst.transform.localScale = Vector3.one;
            var rs = inst.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
            float s = alto / Mathf.Max(b.size.y, 0.01f);
            inst.transform.localScale = Vector3.one * s;
            inst.transform.position = jefe.position - new Vector3(b.center.x, b.min.y, b.center.z) * s;
            inst.transform.SetParent(jefe, true);
            return inst;
        }

        static Animator Animador(GameObject modelo, string controlador)
        {
            var anim = modelo.GetComponentInChildren<Animator>() ?? modelo.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controlador.StartsWith("Assets/") ? controlador : Jefes + controlador);
            anim.applyRootMotion = false;
            return anim;
        }

        // Tinta de El Olvido sobre un modelo (los guardianes copiados por la criatura, su forma real).
        static void Tinta(GameObject modelo, float alto, bool empiezaDerretido, float escalaLetras)
        {
            var t = modelo.AddComponent<TintaOlvido>();
            t.materialTinta = AssetDatabase.LoadAssetAtPath<Material>(Jefes + "El_Olvido/Materiales/M_Olvido_Tinta.mat");
            t.altura = alto;
            t.empezarDerretido = empiezaDerretido;
            t.escalaLetras = escalaLetras;
        }

        // Pone el comportamiento del jefe, su controlador de animación y los límites de la arena.
        static T Comportamiento<T>(GameObject go, string controlador) where T : Unit404.Integrante3.Jefes.JefeBase
        {
            var j = go.AddComponent<T>();
            j.arenaInicioX = ArenaInicioX; j.arenaFinX = ArenaFinX; j.arenaMedioZ = ArenaFondo / 2f;
            j.materialOnda = MaterialOnda();
            var anim = go.GetComponentInChildren<Animator>() ?? go.transform.Find("Modelo")?.gameObject.AddComponent<Animator>();
            if (anim != null)
            {
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Jefes + controlador);
                anim.applyRootMotion = false;
                j.animator = anim;
            }
            return j;
        }
    }
}
