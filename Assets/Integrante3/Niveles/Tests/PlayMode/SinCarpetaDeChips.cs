using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Integración (2026-12-13): la carpeta de chips del Integrante 1 (ChipFolderUI) se abre sola al empezar un nivel
    /// cuando el robot tiene más chips guardados que espacios, y al abrirse pausa el juego (Time.timeScale = 0).
    /// Estas pruebas cargan los niveles 5-8 y esperan a que pase el tiempo: con la carpeta abierta se quedan
    /// esperando para siempre (un WaitForSeconds no termina nunca). Mientras corren, la carpeta no se abre sola
    /// al cargar un nivel y, si algo la abre (el punto de control), se cierra. En el juego no cambia nada.
    /// </summary>
    [SetUpFixture]
    public class SinCarpetaDeChips
    {
        static readonly Type Carpeta = Type.GetType("ChipFolderUI, Assembly-CSharp");
        GameObject guardian;

        [OneTimeSetUp]
        public void Preparar()
        {
            if (Carpeta == null) return;
            SceneManager.sceneLoaded += AlCargar;
            guardian = new GameObject("SinCarpetaDeChips") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(guardian);
            guardian.AddComponent<Guardian>();
        }

        [OneTimeTearDown]
        public void Soltar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            if (guardian != null) Object.DestroyImmediate(guardian);
        }

        // Antes de su Start (que espera un fotograma para abrirse).
        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            FieldInfo campo = Carpeta.GetField("openAtLevelStart");
            foreach (Object c in Object.FindObjectsByType(Carpeta, FindObjectsInactive.Include, FindObjectsSortMode.None))
                campo?.SetValue(c, false);
        }

        class Guardian : MonoBehaviour
        {
            void Update()
            {
                PropertyInfo abierta = Carpeta.GetProperty("IsOpen");
                MethodInfo cerrar = Carpeta.GetMethod("Close");
                foreach (Object c in FindObjectsByType(Carpeta, FindObjectsSortMode.None))
                    if (abierta != null && (bool)abierta.GetValue(c)) cerrar?.Invoke(c, null);
            }
        }
    }
}
