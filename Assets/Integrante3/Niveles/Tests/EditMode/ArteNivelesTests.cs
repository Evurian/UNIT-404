using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Arte de los niveles 5 a 8 (kits de Blender): misma regla que los niveles 1-4 del Integrante 4.
    /// Un nivel cuya cultura aún no tiene kit se ignora.
    /// </summary>
    public class ArteNivelesTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };

        static Transform[] Kits(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var raiz = GameObject.Find("Nivel").transform;
            var kits = raiz.Cast<Transform>().Where(t => t.name.StartsWith("Kit_")).ToArray();
            if (kits.Length == 0) Assert.Ignore(nivel + " aún no tiene kit de su cultura");
            return kits;
        }

        [TestCaseSource(nameof(Niveles))]
        public void Kit_NuncaSobresaleDeSuCollider(string nivel)
        {
            foreach (var kit in Kits(nivel))
            {
                var bloque = GameObject.Find("Nivel").transform.Find(kit.name.Substring(4));
                Assert.IsNotNull(bloque, "sin bloque para " + kit.name);
                float tope = bloque.GetComponent<Collider>().bounds.max.y;
                var rs = kit.GetComponentsInChildren<Renderer>();
                Bounds vis = rs[0].bounds; foreach (var r in rs) vis.Encapsulate(r.bounds);
                Assert.LessOrEqual(vis.max.y, tope + 0.05f, kit.name + " sobresale del collider");
            }
        }

        [TestCaseSource(nameof(Niveles))]
        public void Kit_ElBloqueGrisQuedaComoColliderInvisible(string nivel)
        {
            foreach (var kit in Kits(nivel))
            {
                var bloque = GameObject.Find("Nivel").transform.Find(kit.name.Substring(4));
                Assert.IsFalse(bloque.GetComponent<MeshRenderer>().enabled, bloque.name + " sigue visible bajo su kit");
                Assert.IsTrue(bloque.GetComponent<Collider>().enabled);
                Assert.IsNull(kit.GetComponentInChildren<Collider>(), kit.name + " no debe traer collider propio");
            }
        }

        // ---- Elementos de juego (elementos_integrante3.py): hijos "Kit_" de su primitiva, que sigue siendo el collider ----

        static Transform[] Elementos(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var raiz = GameObject.Find("Nivel").transform;
            var els = raiz.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Kit_") && t.parent.GetComponent<MeshFilter>() != null).ToArray();
            if (els.Length == 0) Assert.Ignore(nivel + " aún no tiene elementos de su cultura");
            return els;
        }

        [TestCaseSource(nameof(Niveles))]
        public void Elemento_LlenaSuColliderSinSobresalir(string nivel)
        {
            foreach (var el in Elementos(nivel))
            {
                var primitiva = el.parent;
                var col = primitiva.GetComponent<Collider>();
                // el aro del anillo no tiene collider: el trigger esférico de PropulsorRing está en su raíz
                if (col == null && primitiva.name.StartsWith("AroVisual_")) col = primitiva.parent.GetComponent<SphereCollider>();
                Assert.IsNotNull(col, el.name + " no cuelga de una primitiva con collider");
                Assert.IsFalse(primitiva.GetComponent<MeshRenderer>().enabled, primitiva.name + " sigue visible bajo su elemento");
                Assert.IsNull(el.GetComponentInChildren<Collider>(), el.name + " no debe traer collider propio");
                var rs = el.GetComponentsInChildren<Renderer>();
                Bounds vis = rs[0].bounds; foreach (var r in rs) vis.Encapsulate(r.bounds);
                Bounds caja = col.bounds; caja.Expand(0.1f);
                Assert.IsTrue(caja.Contains(vis.min) && caja.Contains(vis.max), el.name + " sobresale de " + primitiva.name);
            }
        }

        [TestCaseSource(nameof(Niveles))]
        public void Elemento_TodoRecolectableYPuntoDeControlTieneArte(string nivel)
        {
            Elementos(nivel);
            foreach (string tag in new[] { "Fragmento", "Glifo", "Propulsor", "Checkpoint" })
                foreach (var go in GameObject.FindGameObjectsWithTag(tag))
                    // el anillo lleva el arte en su aro (AroVisual), que no gira con el empuje de PropulsorRing
                    Assert.IsTrue(go.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("Kit_")), go.name + " (" + tag + ") sigue siendo una primitiva de color");
            Assert.IsNotNull(GameObject.Find("PortalArco"), "falta el arco del portal");
        }

        // ---- Paisaje de fondo (fondos_integrante3.py): fuera del camino, sin colliders ----

        [TestCaseSource(nameof(Niveles))]
        public void Paisaje_QuedaFueraDelCaminoYNoChoca(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var paisaje = GameObject.Find("Paisaje");
            if (paisaje == null) Assert.Ignore(nivel + " aún no tiene paisaje");
            float borde = GameObject.Find("Limites_Derecha").GetComponent<Collider>().bounds.min.z;
            Assert.IsEmpty(paisaje.GetComponentsInChildren<Collider>(), "el paisaje no debe tener colliders");
            var tiras = paisaje.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Paisaje_")).ToArray();
            bool archivo = nivel == "Nivel8_Archivo";          // su capa lejana son los Ecos de las siete culturas
            foreach (string capa in archivo ? new[] { "near", "mid" } : new[] { "near", "mid", "far" })
                foreach (string lado in new[] { "D", "I" })
                    Assert.IsTrue(tiras.Any(r => r.name.StartsWith("Paisaje_" + capa + "_" + lado + "_")), "falta la capa " + capa + " del lado " + lado);
            foreach (var r in tiras)
                Assert.IsTrue(r.bounds.min.z > borde || r.bounds.max.z < -borde, r.name + " invade el camino");
            if (!archivo) return;
            var todo = paisaje.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Eco_")).ToArray();
            var ecos = todo.Where(r => !r.name.StartsWith("Eco_Base_") && !r.name.StartsWith("Eco_Trozo_")).ToArray();
            string[] culturas = { "Mesopotamia", "Egipto", "Grecia", "China", "Mayas", "Aztecas", "Incas" };
            CollectionAssert.AreEquivalent(culturas.Select(c => "Eco_" + c).ToArray(), ecos.Select(r => r.name).ToArray(), "faltan ecos de alguna cultura");
            foreach (var r in todo)
            {
                Assert.AreEqual("UNIT404/Archivo/EcoBorrado", r.sharedMaterial.shader.name, r.name + " no está a medio borrar");
                Assert.IsTrue(r.bounds.min.z > borde || r.bounds.max.z < -borde, r.name + " invade el camino");
            }
            foreach (string c in culturas)                     // cada mundo flota sobre su trozo de tierra arrancada
            {
                var eco = ecos.First(r => r.name == "Eco_" + c).bounds;
                var isla = todo.FirstOrDefault(r => r.name == "Eco_Base_" + c);
                Assert.IsNotNull(isla, "el eco de " + c + " no tiene base");
                Assert.Less(isla.bounds.max.y - eco.min.y, 3.5f, "la base de " + c + " no está pegada bajo su mundo");
                Assert.Greater(isla.bounds.max.y - eco.min.y, -0.5f, "la base de " + c + " queda por debajo de su mundo");
                Assert.IsTrue(isla.bounds.min.x > eco.min.x - 2f && isla.bounds.max.x < eco.max.x + 2f && isla.bounds.size.x > eco.size.x * 0.7f, "la base de " + c + " no está debajo");
                Assert.GreaterOrEqual(todo.Count(r => r.name.StartsWith("Eco_Trozo_" + c + "_")), 5, c + ": sin trozos cayendo");
            }
        }

        // ---- Ambientación como la del Integrante 4: detalles en el suelo, sombras de contacto, nubes y sol ----

        [TestCaseSource(nameof(Niveles))]
        public void Ambientacion_DetallesFueraDelCaminoSinCollidersYCieloQueSeApagaDeNoche(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var suelo = GameObject.Find("Atmosfera_Suelo");
            Assert.IsNotNull(suelo, "faltan los detalles del suelo");
            var detalles = suelo.GetComponentsInChildren<Renderer>();
            Assert.Greater(detalles.Length, 60, "muy pocos detalles");
            Assert.IsEmpty(suelo.GetComponentsInChildren<Collider>(), "los detalles no deben chocar");
            foreach (var r in detalles)
                Assert.Greater(Mathf.Abs(r.bounds.center.z), 4f, r.name + " está en el camino");
            Assert.IsNotNull(GameObject.Find("Atmosfera_Sombras"), "faltan las sombras de contacto");
            var arena = Object.FindFirstObjectByType(System.Type.GetType("Unit404.Integrante3.AmbienteArena, Assembly-CSharp"));
            var cielo = (SpriteRenderer[])arena.GetType().GetField("cielo").GetValue(arena);
            if (nivel == "Nivel8_Archivo") Assert.IsEmpty(cielo, "el Archivo no tiene cielo");
            else
            {
                Assert.GreaterOrEqual(cielo.Length, 18, "nubes a los dos lados y el sol");
                Assert.IsTrue(cielo.All(s => s != null), "sprite del cielo sin asignar");
            }
        }

        // ---- Props de cultura (props_integrante3.py) y noche de la arena ----

        [TestCaseSource(nameof(Niveles))]
        public void Props_HayVariosYNoTapanNadaDelJuego(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var raiz = GameObject.Find("Nivel").transform;
            var props = raiz.Cast<Transform>().Where(t => t.name.StartsWith("Prop_") || t.name.StartsWith("Puerta")).ToArray();
            if (props.Length == 0) Assert.Ignore(nivel + " aún no tiene props");
            Assert.GreaterOrEqual(props.Length, 8, "muy pocos props");
            var juego = new[] { "Fragmento", "Glifo", "Propulsor", "Checkpoint", "Obstaculo", "Observador", "Jefe" }
                .SelectMany(GameObject.FindGameObjectsWithTag).Select(g => g.GetComponent<Collider>()).Where(c => c != null).ToArray();
            foreach (var p in props)
            {
                var b = p.GetComponent<Collider>().bounds;
                b.Expand(-0.05f);
                foreach (var c in juego)
                    Assert.IsFalse(b.Intersects(c.bounds), p.name + " tapa " + c.name);
                Assert.IsTrue(raiz.Find("Kit_" + p.name) != null, p.name + " no tiene su prop");
            }
        }

        [TestCaseSource(nameof(Niveles))]
        public void NocheArena_SeMontaConBrasasYPostproceso(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var tipo = System.Type.GetType("Unit404.Integrante3.AmbienteArena, Assembly-CSharp");
            var a = Object.FindFirstObjectByType(tipo);
            Assert.IsNotNull(a, "falta AmbienteArena");
            foreach (string campo in new[] { "sol", "contraluz", "camara", "brasas", "volumenDia", "volumenNoche" })
                Assert.IsNotNull(tipo.GetField(campo).GetValue(a) as Object, "AmbienteArena sin " + campo);
            var esNoche = tipo.GetMethod("EsNoche");
            Assert.IsTrue((bool)esNoche.Invoke(null, new object[] { 140f, 120f, 160f, false }), "dentro de la arena es de noche");
            Assert.IsFalse((bool)esNoche.Invoke(null, new object[] { 100f, 120f, 160f, false }), "fuera de la arena es de día");
            Assert.IsFalse((bool)esNoche.Invoke(null, new object[] { 140f, 120f, 160f, true }), "al vencer al jefe vuelve el día");
        }
    }
}
